using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Keeps the openings on this device and in the cloud the same. Everything is always saved on the device first,
// so the app works without internet and without an account.
//
// For every opening we remember how it looked at the last sync (file hash here, version number there):
//   changed on one side  -> the other side takes it over
//   changed on both      -> all lines of both are kept
//   deleted on one side  -> deleted on the other one, unless it was changed there
public class CloudSync
{
    public class Row
    {
        public string id;
        public string name;
        public bool white;
        public string pgn;
        public bool deleted;
        public long version;
    }
    private class Known { public string hash; public long version; }
    private class SyncState
    {
        public string userId;
        public Dictionary<string, Known> openings = new Dictionary<string, Known>();
    }

    private const string Table = "/rest/v1/openings";
    private const int DownloadSize = 40;   // openings per request

    private static string StatePath => Path.Combine(Application.persistentDataPath, "cloud_state.json");

    private readonly CloudClient client;
    private readonly Board board;          // helper board of the main menu, reads and writes PGN
    private SyncState state;

    public bool Ok { get; private set; }
    public string Error { get; private set; }            // text for the user
    public bool OpeningsChanged { get; private set; }    // the list in the menu has to be drawn again

    private static List<Opening> Openings => GameManager.instance.openings;

    public CloudSync(CloudClient client, Board board)
    {
        this.client = client;
        this.board = board;
    }

    // menuOpen: stops as soon as the menu is left, an opening that is open on the board must not change
    // afterLocalChanges: called when nothing on this device is changed any more, only uploads follow
    public IEnumerator Run(Func<bool> menuOpen, Action afterLocalChanges)
    {
        Ok = false;
        Error = null;

        // 1. What is in the cloud? First only the version numbers
        yield return client.Request("GET", Table + "?select=id,version,deleted");
        if (!client.Ok) yield break;
        LoadState();
        Dictionary<string, Row> cloud = Rows().ToDictionary(r => r.id);

        // 2. Download what is new there or missing here
        List<string> download = cloud.Values.Where(r => !r.deleted && (r.version != KnownVersion(r.id) || !Openings.Exists(o => o.id == r.id)))
                                            .Select(r => r.id).ToList();
        for (int i = 0; i < download.Count; i += DownloadSize)
        {
            string ids = string.Join(",", download.Skip(i).Take(DownloadSize));
            yield return client.Request("GET", Table + "?select=id,name,white,pgn,deleted,version&id=in.(" + ids + ")");
            if (!client.Ok) yield break;
            foreach (Row row in Rows()) cloud[row.id] = row;
        }

        if (!menuOpen()) yield break;

        // 3. Change this device (no waiting in here, so the user cannot change anything in between)
        List<Opening> upload = CompareOpenings(cloud);
        List<string> delete = CompareDeleted(cloud);
        SaveState();
        afterLocalChanges();

        // 4. Change the cloud. One by one, so an opening that is too big does not stop the others
        foreach (string id in delete)
        {
            yield return Upload(new Row { id = id, name = "", pgn = "", deleted = true }, null);
            if (client.Ok)
            {
                state.openings.Remove(id);
                ForgetDeleted(id);
            }
            else if (client.Status == 0) yield break;
        }
        foreach (Opening opening in upload)
        {
            if (!menuOpen()) break;
            if (!Openings.Contains(opening)) continue;   // deleted meanwhile, next sync
            string hash = opening.FileHash();
            yield return Upload(new Row { id = opening.id, name = opening.name, white = opening.color, pgn = PgnWerkzeug.Export(new[] { opening }, board) }, hash);
            if (client.Status == 0) yield break;   // no internet
        }
        SaveState();
        Ok = Error == null && menuOpen();
    }

    // ---------- Compare ----------

    private List<Opening> CompareOpenings(Dictionary<string, Row> cloud)
    {
        var upload = new List<Opening>();
        foreach (Opening opening in Openings.ToList())
        {
            if (string.IsNullOrEmpty(opening.id))
            {
                opening.id = Guid.NewGuid().ToString();
                opening.SaveGame(opening.name);
            }
            state.openings.TryGetValue(opening.id, out Known known);
            cloud.TryGetValue(opening.id, out Row row);
            bool changedHere = known == null || known.hash != opening.FileHash();
            bool changedThere = row != null && row.version != known?.version;

            if (row == null || changedHere && (!changedThere || row.deleted)) upload.Add(opening);
            else if (changedThere && row.deleted) DeleteHere(opening);
            else if (changedThere && !changedHere) TakeOver(opening, row);
            else if (changedThere)
            {
                Merge(opening, row);
                upload.Add(opening);
            }
        }
        foreach (Row row in cloud.Values)
            if (!row.deleted && !DeletedIds.Contains(row.id) && !Openings.Exists(o => o.id == row.id)) TakeOver(null, row);
        return upload;
    }

    // Only what the user deleted himself. An opening that is missing for another reason (broken file) comes back from the cloud.
    private List<string> CompareDeleted(Dictionary<string, Row> cloud)
    {
        var delete = new List<string>();
        foreach (string id in DeletedIds.ToList())
        {
            bool inCloud = cloud.TryGetValue(id, out Row row) && !row.deleted;
            if (inCloud && row.version == KnownVersion(id)) { delete.Add(id); continue; }
            if (inCloud) TakeOver(null, row);   // changed on another device: keep it
            ForgetDeleted(id);
        }
        return delete;
    }
    private static List<string> DeletedIds => GameManager.instance.openingTreesData.deletedIds;
    private static void ForgetDeleted(string id)
    {
        DeletedIds.Remove(id);
        GameManager.instance.openingTreesData.Save();
    }

    // ---------- This device ----------

    private void TakeOver(Opening old, Row row)
    {
        if (old != null) old.DeleteOpening(old.name);

        Opening opening = ReadRow(row, Opening.FreeName(row.name, Openings.Where(o => o != old).Select(o => o.name)));
        opening.id = row.id;
        if (old == null) Openings.Add(opening);
        else
        {
            TrainingStats.Current.RenameOpening(old.name, opening.name);
            old.name = opening.name;      // same object: an open dialog may still use it
            old.color = opening.color;
            old.moves = opening.moves;
            old.rootNode = opening.rootNode;
            UnityEngine.Object.Destroy(old.startPos);   // new preview picture
            old.startPos = null;
            opening = old;
        }
        opening.SaveGame(opening.name);
        SaveNames();
        state.openings[row.id] = new Known { hash = opening.FileHash(), version = row.version };
    }

    private void Merge(Opening opening, Row row)
    {
        const string temporary = "cloud_merge";   // reading a PGN saves a file
        Opening other = ReadRow(row, temporary);
        other.DeleteOpening(temporary);
        AddLines(opening.rootNode, other.rootNode);
        opening.SaveGame(opening.name);
        state.openings[row.id] = new Known { hash = "", version = row.version };   // hash "" = still has to be uploaded
        OpeningsChanged = true;
    }

    private static void AddLines(Node to, Node from)
    {
        foreach (Node child in from.children)
        {
            Node same = to.children.Find(c => c.move.Equals(child.move));
            if (same != null) { AddLines(same, child); continue; }
            child.parentNode = to;
            to.addChild(child);
        }
    }

    private void DeleteHere(Opening opening)
    {
        opening.DeleteOpening(opening.name);
        Openings.Remove(opening);
        SaveNames();
        TrainingStats.Current.RemoveOpening(opening.name);
        state.openings.Remove(opening.id);
    }

    private void SaveNames()
    {
        OpeningTreesData data = GameManager.instance.openingTreesData;
        data.openingNames = Openings.Select(o => o.name).ToList();
        data.Save();
        OpeningsChanged = true;
    }

    private Opening ReadRow(Row row, string name)
    {
        Opening opening = PgnWerkzeug.Import(row.pgn, board, _ => name, out _).FirstOrDefault()
                       ?? new Opening(name, row.white, null, new List<Move>());   // no moves yet
        opening.color = row.white;
        return opening;
    }

    // ---------- Cloud ----------

    private IEnumerator Upload(Row row, string hash)
    {
        string json = new JObject { ["id"] = row.id, ["name"] = row.name, ["white"] = row.white, ["pgn"] = row.pgn, ["deleted"] = row.deleted }.ToString(Formatting.None);
        yield return client.Request("POST", Table + "?on_conflict=user_id,id&select=id,version", json, "resolution=merge-duplicates,return=representation");
        if (client.Ok) state.openings[row.id] = new Known { hash = hash, version = Rows()[0].version };
        else if (client.Status == 0) yield break;   // no internet
        else if (client.Answer.Contains("limit_openings")) Error = "Cloud is full: 200 openings are the limit";
        else if (client.Answer.Contains("limit_storage")) Error = "Cloud is full: your openings are too big";
        else if (client.Answer.Contains("openings_pgn_check")) Error = Lang.T("\"{0}\" is too big for the cloud", row.name);
        else Error = "Not everything was saved in the cloud";
    }

    private List<Row> Rows() { return JsonConvert.DeserializeObject<List<Row>>(client.Answer); }

    private long KnownVersion(string id) { return state.openings.TryGetValue(id, out Known known) ? known.version : -1; }

    private void LoadState()
    {
        state = null;
        if (File.Exists(StatePath)) state = JsonConvert.DeserializeObject<SyncState>(File.ReadAllText(StatePath));
        if (state == null || state.userId != client.UserId) state = new SyncState { userId = client.UserId };   // other account
    }
    private void SaveState() { File.WriteAllText(StatePath, JsonConvert.SerializeObject(state)); }

    public static void ForgetState() { File.Delete(StatePath); }
}

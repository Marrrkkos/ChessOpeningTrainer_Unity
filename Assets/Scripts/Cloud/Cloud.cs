using System;
using System.Collections;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Account and sync for the whole app. Only exists when CloudConfig is filled in.
// Syncs after the start, after the sign-in, when coming back to the app and shortly after something was changed,
// but only while the main menu is open (nobody should lose the line he is just playing).
public class Cloud : MonoBehaviour
{
    private const float WaitAfterChange = 3f;
    private const float WaitAfterError = 60f;

    public static Cloud instance;
    public static event Action Changed;        // status text or account changed

    public CloudClient Client { get; private set; }
    public string StatusText { get; private set; } = "";
    public bool Busy { get; private set; }

    private bool syncWanted;
    private float nextSync;
    private bool signInReturned;               // only handle the return address once
    private HttpListener pcListener;

    // Called by Opening and TrainingStats after every save
    public static void RequestSync()
    {
        if (instance == null || instance.Busy && !instance.localChangesDone) return;   // these saves come from the sync itself
        instance.syncWanted = true;
        instance.nextSync = Time.unscaledTime + WaitAfterChange;
    }
    private bool localChangesDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (CloudConfig.Enabled && instance == null) Create(CloudConfig.Url, CloudConfig.PublishableKey);
    }
    public static void Create(string url, string key)
    {
        var go = new GameObject("Cloud");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Cloud>();
        instance.Client = new CloudClient(url, key);
        instance.syncWanted = true;
        Application.deepLinkActivated += instance.OnDeepLink;
        if (!string.IsNullOrEmpty(Application.absoluteURL)) instance.OnDeepLink(Application.absoluteURL);   // app was closed meanwhile
    }

    private void OnDestroy()
    {
        Application.deepLinkActivated -= OnDeepLink;
        pcListener?.Close();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus) return;
        syncWanted = true;
        nextSync = Time.unscaledTime + 1f;
    }

    private void Update()
    {
        if (!syncWanted || Busy || Time.unscaledTime < nextSync || !Client.SignedIn || !MenuOpen) return;
        syncWanted = false;
        StartCoroutine(Sync());
    }

    private static bool MenuOpen => AppMenue.instance != null && AppMenue.instance.gameObject.activeInHierarchy && GameManager.instance.openingTreesData != null
                                 && AppMenue.instance.loader.Loaded;

    // ---------- Sign-in ----------

    public void SignIn()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        string redirect = CloudConfig.AppRedirect;
#else
        string redirect = CloudConfig.PcRedirect;
        StartCoroutine(WaitForBrowser());
#endif
        signInReturned = false;
        Application.OpenURL(Client.StartSignIn(redirect));
        Show("Finish the sign-in in your browser");
    }

    private void OnDeepLink(string address)
    {
        if (signInReturned || !Client.WaitsForSignIn || !address.StartsWith(CloudConfig.AppRedirect)) return;
        signInReturned = true;
        StartCoroutine(FinishSignIn(address));
    }

    // PC: the browser returns to a small local address
    private IEnumerator WaitForBrowser()
    {
        pcListener?.Close();
        pcListener = new HttpListener();
        pcListener.Prefixes.Add(CloudConfig.PcRedirect);
        pcListener.Start();
        Task<HttpListenerContext> wait = pcListener.GetContextAsync();
        while (!wait.IsCompleted) yield return null;
        if (wait.IsFaulted || wait.IsCanceled) yield break;   // a new sign-in was started

        byte[] page = Encoding.UTF8.GetBytes("<meta charset=utf-8><h2>" + Lang.T("You can close this window and go back to Repertoire Forge.") + "</h2>");
        wait.Result.Response.ContentType = "text/html";
        wait.Result.Response.ContentLength64 = page.Length;
        wait.Result.Response.OutputStream.Write(page, 0, page.Length);
        wait.Result.Response.Close();
        string address = wait.Result.Request.Url.ToString();
        pcListener.Close();
        pcListener = null;
        yield return FinishSignIn(address);
    }

    public IEnumerator FinishSignIn(string address)
    {
        yield return Client.FinishSignIn(address);
        syncWanted = Client.Ok;
        nextSync = 0f;
        Show(Client.Ok ? "Signed in" : "The sign-in did not work. Please try again");
    }

    public void SignOut()
    {
        Client.SignOut();
        Show("");
    }

    public IEnumerator DeleteAccount()
    {
        Busy = true;
        Show("Deleting your account …");
        yield return Client.Request("POST", "/rest/v1/rpc/delete_account", "{}");
        Busy = false;
        if (Client.Ok)
        {
            Client.SignOut();
            CloudSync.ForgetState();
        }
        Show(Client.Ok ? "Your account and its data were deleted" : "That did not work. Please check your internet connection");
    }

    // ---------- Sync ----------

    public IEnumerator Sync()
    {
        Busy = true;
        localChangesDone = false;
        Show("Syncing …");

        BoardPreviewLoader loader = AppMenue.instance.loader;
        var sync = new CloudSync(Client, loader.dummyBoard);
        yield return sync.Run(() => MenuOpen, () => localChangesDone = true);
        if (sync.OpeningsChanged) loader.LoadPreviews();
        if (sync.Ok) yield return SyncStats();

        Busy = false;
        localChangesDone = false;
        if (!sync.Ok && Client.SignedIn)
        {
            syncWanted |= sync.Error == null;   // "cloud is full" does not get better by trying again
            nextSync = Time.unscaledTime + WaitAfterError;
        }
        Show(!Client.SignedIn ? "Please sign in again"
           : sync.Ok ? "Your openings are saved in the cloud"
           : sync.Error ?? "No connection. Your openings are saved on this device");
    }

    // Trainings on two devices without internet cannot be added up: the bigger number wins, solved endgames are combined
    private IEnumerator SyncStats()
    {
        yield return Client.Request("GET", "/rest/v1/profiles?select=stats");
        if (!Client.Ok) yield break;
        var rows = JArray.Parse(Client.Answer);
        string cloud = rows.Count > 0 ? (string)rows[0]["stats"] : "";
        if (cloud != "") TrainingStats.Combine(JsonConvert.DeserializeObject<TrainingStats>(cloud));

        string mine = JsonConvert.SerializeObject(TrainingStats.Current);
        if (mine != cloud && TrainingStats.Current.trainings > 0)
            yield return Client.Request("POST", "/rest/v1/profiles?on_conflict=user_id", new JObject { ["stats"] = mine }.ToString(), "resolution=merge-duplicates");
    }

    private void Show(string text)
    {
        StatusText = text;
        Changed?.Invoke();
    }
}

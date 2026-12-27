using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

// Sign-in and requests to Supabase (plain web requests, no SDK). Knows nothing about openings.
public class CloudClient
{
    private const string RefreshTokenKey = "cloud_refresh_token";
    private const string VerifierKey = "cloud_verifier";   // saved, because Android may close the app while the browser is open

    private readonly string url;
    private readonly string key;
    private string accessToken;
    private DateTime accessTokenEnd;

    public string UserId { get; private set; }
    public string Email { get; private set; }
    public bool SignedIn => PlayerPrefs.GetString(RefreshTokenKey) != "";

    // Result of the last request
    public bool Ok { get; private set; }
    public string Answer { get; private set; }
    public long Status { get; private set; }

    public CloudClient(string url, string key)
    {
        this.url = url.TrimEnd('/');
        this.key = key;
    }

    // ---------- Sign-in with Google in the browser (OAuth with PKCE) ----------

    public string StartSignIn(string redirect)
    {
        byte[] random = new byte[48];
        using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(random);
        string verifier = Base64Url(random);
        PlayerPrefs.SetString(VerifierKey, verifier);
        PlayerPrefs.Save();

        using SHA256 sha = SHA256.Create();
        string challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        return url + "/auth/v1/authorize?provider=google&prompt=select_account&redirect_to=" + Uri.EscapeDataString(redirect)
             + "&code_challenge=" + challenge + "&code_challenge_method=s256";
    }

    public bool WaitsForSignIn => PlayerPrefs.GetString(VerifierKey) != "";

    public IEnumerator FinishSignIn(string returnUrl)
    {
        string code = QueryValue(returnUrl, "code");
        string verifier = PlayerPrefs.GetString(VerifierKey);
        PlayerPrefs.DeleteKey(VerifierKey);
        if (code == null || verifier == "") { Ok = false; yield break; }

        var body = new JObject { ["auth_code"] = code, ["code_verifier"] = verifier };
        yield return Send("POST", "/auth/v1/token?grant_type=pkce", body.ToString(), null, false);
        if (Ok) ReadSession();
    }

    public void SignOut()
    {
        accessToken = null;
        UserId = Email = null;
        PlayerPrefs.DeleteKey(RefreshTokenKey);
        PlayerPrefs.Save();
    }

    private IEnumerator RefreshSession()
    {
        var body = new JObject { ["refresh_token"] = PlayerPrefs.GetString(RefreshTokenKey) };
        yield return Send("POST", "/auth/v1/token?grant_type=refresh_token", body.ToString(), null, false);
        if (Ok) ReadSession();
        else if (Status == 400 || Status == 401 || Status == 403) SignOut();   // session ended on the server, no network problem
    }

    private void ReadSession()
    {
        JObject session = JObject.Parse(Answer);
        accessToken = (string)session["access_token"];
        accessTokenEnd = DateTime.UtcNow.AddSeconds((int)session["expires_in"] - 60);
        PlayerPrefs.SetString(RefreshTokenKey, (string)session["refresh_token"]);
        PlayerPrefs.Save();

        // user id and e-mail are in the token itself
        string claims = accessToken.Split('.')[1].Replace('-', '+').Replace('_', '/');
        claims = claims.PadRight((claims.Length + 3) / 4 * 4, '=');
        JObject user = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(claims)));
        UserId = (string)user["sub"];
        Email = (string)user["email"];
    }

    // ---------- Requests ----------

    // Check Ok, Status and Answer afterwards
    public IEnumerator Request(string method, string path, string json = null, string prefer = null)
    {
        Ok = false;
        Status = 0;
        Answer = "";
        if (!SignedIn) yield break;
        if (accessToken == null || DateTime.UtcNow > accessTokenEnd)
        {
            yield return RefreshSession();
            if (!Ok) yield break;
        }
        yield return Send(method, path, json, prefer, true);
    }

    private IEnumerator Send(string method, string path, string json, string prefer, bool asUser)
    {
        using var request = new UnityWebRequest(url + path, method, new DownloadHandlerBuffer(),
            json != null ? new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)) : null);
        request.timeout = 20;
        request.SetRequestHeader("apikey", key);
        if (json != null) request.SetRequestHeader("Content-Type", "application/json");
        if (asUser) request.SetRequestHeader("Authorization", "Bearer " + accessToken);
        if (prefer != null) request.SetRequestHeader("Prefer", prefer);

        yield return request.SendWebRequest();

        Ok = request.result == UnityWebRequest.Result.Success;
        Status = request.responseCode;
        Answer = request.downloadHandler.text;
        if (!Ok) Debug.LogWarning("Cloud " + method + " " + path.Split('?')[0] + ": " + Status + " " + request.error + " " + Answer);
    }

    private static string Base64Url(byte[] data) { return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }

    public static string QueryValue(string address, string name)
    {
        int start = address.IndexOf('?');
        if (start < 0) return null;
        foreach (string pair in address.Substring(start + 1).Split('#')[0].Split('&'))
            if (pair.StartsWith(name + "=")) return Uri.UnescapeDataString(pair.Substring(name.Length + 1));
        return null;
    }
}

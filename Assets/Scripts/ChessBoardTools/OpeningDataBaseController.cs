using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System; // Für Exception Handling beim Parsen
using UnityEngine.UI;

public class OpeningDataBaseController : MonoBehaviour
{
    public Board board;
    public List<OpeningLineController> openingLineControllers;
    public TMP_Text titleText;   // 08.12. Design: "Opening Database: Ruy Lopez (C60)"
    public TMP_Text statusText;  // 08.12. Design: Laden / keine Verbindung / keine Partien statt Platzhalter-Zeilen

    // 08.12. Design: Statuszeile der Karte (leer = ausgeblendet)
    public void ZeigeStatus(string text)
    {
        if (statusText == null) return;
        statusText.text = Lang.T(text);
        statusText.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    // 08.12. Design: beim Öffnen der Szene mit ausgeschalteter DB nicht nur eine leere Karte zeigen
    void OnEnable()
    {
        if (board != null && board.gameController != null && !board.gameController.openingDataBaseActive && !ZeilenSichtbar())
            ZeigeStatus(AusText);
    }
    const string AusText = "<color=#F4EADC>Opening DB is off</color>\n<size=88%>Tap Opening DB above to see master games</size>";   // v40: Titel + Hinweis (nur Anzeige)

    bool ZeilenSichtbar()
    {
        foreach (var c in openingLineControllers) if (c != null && c.gameObject.activeSelf) return true;
        return false;
    }

    // 08.12. Design: kleines Label "OPENING DB" (leise, gesperrt) + Eröffnungsname + ECO leise – Name ist die Hauptsache
    public static string TitelFormat(string name, string eco)
    {
        string label = "<color=#A8977F><size=70%><cspace=0.12em>" + Lang.T("OPENING DB") + "</cspace></size></color>";
        if (string.IsNullOrEmpty(name)) return label;
        return label + "   " + name + (string.IsNullOrEmpty(eco) ? "" : "  <color=#A8977F>" + eco + "</color>");
    }
    private readonly string baseUrl = "https://explorer.lichess.ovh/masters";


    private int maxRetries = 3;
    private int currentRetryCount = 0; 
    private float retryDelay = 3.0f;


    [System.Serializable]
    public class LichessOpeningData
    {   
        public int white;
        public int draws;
        public int black;
        public LichessMove[] moves;
        public LichessOpening opening;
    }

    [System.Serializable]
    public class LichessOpening
    {
        public string eco;
        public string name;
    }

    [System.Serializable]
    public class LichessMove
    {
        public string uci;
        public string san;
        public int white;
        public int draws;
        public int black;
    }

    public void GetOpeningMoves(List<Move> gameMoves)
    {
    
        currentRetryCount = 0;
        if (!ZeilenSichtbar()) ZeigeStatus("Loading games…");   // alte Zeilen bleiben bis zur Antwort stehen (kein Flackern)
        
        StopAllCoroutines(); 
        StartCoroutine(FetchOpeningData(gameMoves));
    }

    IEnumerator FetchOpeningData(List<Move> gameMoves)
    {
        string url = $"{baseUrl}?play={BoardUtil.GameToUCI(gameMoves, false)}";

        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            webRequest.timeout = 5;
            yield return webRequest.SendWebRequest();

            switch (webRequest.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    Debug.LogWarning($"Netzwerkfehler: {webRequest.error}");
                    HandleNetworkError(gameMoves);
                    break;

                case UnityWebRequest.Result.Success:
                    currentRetryCount = 0; 
                    ParseText(webRequest.downloadHandler.text, gameMoves);
                    break;
            }
        }
    }

    private void HandleNetworkError(List<Move> gameMoves)
    {
        ClearOpeningLines();
        ZeigeStatus(currentRetryCount < maxRetries ? "No connection – retrying…" : "No connection to the opening database");

        if (currentRetryCount < maxRetries)
        {
            currentRetryCount++;
            StartCoroutine(RetryFetch(gameMoves));
        }
        else
        {
            return;
        }
    }

    IEnumerator RetryFetch(List<Move> gameMoves)
    {
        yield return new WaitForSeconds(retryDelay);
        StartCoroutine(FetchOpeningData(gameMoves));
    }

    public void ParseText(string text, List<Move> gameMoves)
    {
        try 
        {
            LichessOpeningData data = JsonUtility.FromJson<LichessOpeningData>(text);

            if (data == null || data.moves == null)
            {
                HandleNetworkError(gameMoves);
                return;
            }

            ClearOpeningLines();
            ZeigeStatus(data.moves.Length == 0 ? "No master games from this position" : "");

            if (titleText != null)
                titleText.text = data.opening != null && !string.IsNullOrEmpty(data.opening.name)
                    ? TitelFormat(data.opening.name, data.opening.eco)
                    : TitelFormat(null, null);

            int ply = gameMoves != null ? gameMoves.Count : 0;
            string prefix = (ply / 2 + 1) + (ply % 2 == 0 ? ". " : "... ");

            for (int i = 0; i < data.moves.Length; i++)
            {
                if (i >= openingLineControllers.Count) break; 

                LichessMove move = data.moves[i];
                float totalGames = move.white + move.draws + move.black;
                
                if (totalGames > 0)
                {
                    float whiteWinRate = (move.white / totalGames) * 100f;
                    float drawRate = (move.draws / totalGames) * 100f;
                    float blackWinRate = (move.black / totalGames) * 100f;

                    openingLineControllers[i].gameObject.SetActive(true);
                    openingLineControllers[i].SetMove(move.uci, prefix + move.san, whiteWinRate, drawRate, blackWinRate, (long)totalGames);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Parse-Exception: {e.Message}");
            HandleNetworkError(gameMoves);
        }
    }

    private void ClearOpeningLines()
    {
        foreach (var controller in openingLineControllers)
        {
            controller.gameObject.SetActive(false); 
        }
    }

    public void SetActive(bool active)
    {
        board.gameController.openingDataBaseActive = active;
        if (active)
        {
            GetOpeningMoves(board.currentGame.playedMoves);
        }
        else 
        {
            ClearOpeningLines();
            ZeigeStatus(AusText);
        }
    }
}
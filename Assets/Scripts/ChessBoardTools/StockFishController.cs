using TMPro;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

public class StockFishController : MonoBehaviour
{


    public Board board;
    public DrawOnBoard drawOnBoard;
#if UNITY_ANDROID && !UNITY_EDITOR
    // IL2CPP kann System.Diagnostics.Process nicht → Start über Java (Assets/Plugins/Android/EngineProcess.java)
    private AndroidJavaObject engineProcess;
#else
    private Process engineProcess;
    private StreamWriter engineInput;
#endif
    public TMP_Text[] evalLines;
    public SliderControllerFillStand engineBarSliderController;
    // Wir nutzen ein Thread-sicheres Queue oder einen StringBuilder für die Antworten
    private StringBuilder outputBuffer = new StringBuilder();
    private readonly object lockObject = new object();
    private int currentArrowCount = 0;
    private int currentCores = 0;

    private Dictionary<int, string> currentTopMoves = new Dictionary<int, string>();
    private Dictionary<int, string> currentPvTexts = new Dictionary<int, string>();
    private Dictionary<int, string> currentEvals = new Dictionary<int, string>(); // NEU
    // 08.12. Design: Tiefe je Linie, Engine-Name (aus "id name"), Status-Pille oben ("Stockfish 17 · 3 Lines")
    private Dictionary<int, int> currentDepths = new Dictionary<int, int>();
    public TMP_Text statusLabel;
    private string engineName = "Stockfish";
    private bool whiteToMove = true;
    private char[] analysedBoard;
    private int moveNumber = 1;
    public void DrawStockFishArrows(List<Move> gameMoves)
    {
        SendCommand("stop");
        SendReady();
        currentTopMoves.Clear();
        currentPvTexts.Clear(); currentEvals.Clear(); currentDepths.Clear();
        endZustand = 0;   // v75
        drawOnBoard.arrow.ClearArrows(1);
        if (paused) return;
        whiteToMove = board.currentGame.currentPlayer == 0;
        bool blackStarted = whiteToMove == (gameMoves.Count % 2 == 1);
        moveNumber = (gameMoves.Count + (blackStarted ? 1 : 0)) / 2 + 1;
        analysedBoard = UciZuSan.BrettAus(board);

        SendCommand("position fen " + board.currentGame.startFen + " moves " + BoardUtil.GameToUCI(gameMoves, true));
        SendCommand("go infinite");
    }

    // ---------- Stockfish as opponent (endgame trainer) ----------
    // Uses the same process as the analysis: a second engine would need the memory twice.
    [HideInInspector] public bool opponentMode;   // analysis pauses
    private Action<string, int> moveCallback;
    private string moveCommand;
    private bool moveStarted;
    private int moveScore;

    // Calls back with the move in UCI notation and the score in centipawns from Stockfish's point of view
    public void AskForMove(Game game, int milliseconds, Action<string, int> onMove)
    {
        moveCallback = onMove;
        moveCommand = "position fen " + game.startFen + " moves " + BoardUtil.GameToUCI(game.playedMoves, true) + "\ngo movetime " + milliseconds;
        moveStarted = false;
        SendCommand("stop");
        SendReady();
    }

    // Everything before the last "readyok" still belongs to the old position
    private int openReady;
    private void SendReady()
    {
        openReady++;
        SendCommand("isready");
    }
    private bool IsOutdated(string line)
    {
        if (line.Trim() != "readyok") return openReady > 0;
        openReady--;
        return true;
    }
    public void CancelMove()
    {
        if (moveCallback == null) return;
        moveCallback = null;
        SendCommand("stop");
    }
    private void ReadOpponentMove()
    {
        string answer = null;
        foreach (string rawLine in ReadOutput().Split('\n'))
        {
            string line = rawLine.Trim();
            if (!moveStarted)
            {
                IsOutdated(line);
                if (openReady > 0) continue;
                moveStarted = true;
                moveScore = 0;
                currentArrowCount = 0;   // analysis sets its own number of lines again
                SendCommand("setoption name MultiPV value 1");
                SendCommand(moveCommand);
            }
            else if (line.StartsWith("info") && line.Contains(" score "))
            {
                int mate = GetIntAfter(line, "mate");
                moveScore = mate != 0 ? (mate > 0 ? 10000 : -10000) : GetIntAfter(line, "cp");
            }
            else if (line.StartsWith("bestmove "))
            {
                answer = line.Split(' ')[1];
            }
            else IsOutdated(line);   // keeps counting
        }
        if (answer == null) return;
        Action<string, int> callback = moveCallback;
        moveCallback = null;
        callback(answer, moveScore);
    }

    public void ChangeSettings()
    {
        currentArrowCount = GameManager.instance.settings.engineArrowCount;

        SendCommand("stop");

        currentCores = GameManager.instance.settings.EngineCores;
        SendCommand("setoption name Threads value " + currentCores);
        SendCommand("setoption name MultiPV value " + currentArrowCount);
        UpdateStatusLabel();
        for (int i = AnzeigeLinien(); i < evalLines.Length; i++) ClearLine(i);   // weniger Linien eingestellt: alte Züge nicht stehen lassen

        if (board.gameController.stockFishActive)
        {
            DrawStockFishArrows(board.currentGame.playedMoves);
        }
    }

    void OnEnable()
    {
        engineBarSliderController.SetMinMax(-500, 500);
        currentArrowCount = 0;   // MultiPV nach jedem (Neu-)Start wieder setzen

        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            engineProcess = new AndroidJavaObject("com.repertoireforge.engine.EngineProcess", EnginePath());
#else
            engineProcess = new Process();
            engineProcess.StartInfo.FileName = EnginePath();
            engineProcess.StartInfo.UseShellExecute = false;
            engineProcess.StartInfo.RedirectStandardInput = true;
            engineProcess.StartInfo.RedirectStandardOutput = true;
            engineProcess.StartInfo.CreateNoWindow = true;

            // Event-basiertes Auslesen (läuft in einem Hintergrund-Thread, Update holt die Zeilen ab)
            engineProcess.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    lock (lockObject)
                    {
                        outputBuffer.AppendLine(e.Data);
                    }
                }
            };

            engineProcess.Start();
            engineProcess.BeginOutputReadLine();
            engineInput = engineProcess.StandardInput;
#endif

            openReady = 0;
            ReadOutput();   // Rest des vorigen Prozesses
            SendCommand("uci");
            if (Breitbild.Aktiv) SendCommand("setoption name Hash value 256");   // PC has more memory (MB)
            SendReady();
        }
        catch (Exception e)
        {
            // Ohne Engine läuft der Rest der App normal weiter
            UnityEngine.Debug.LogError("Stockfish konnte nicht gestartet werden: " + e.Message);
            engineProcess = null;
            engineName = Lang.T("Engine unavailable");
            UpdateStatusLabel();
        }
    }

    // App in the background: no engine, it would only use up the battery (and Android may close it anyway)
    void OnApplicationPause(bool pause)
    {
        if (pause) OnDisable();
        else if (engineProcess == null)
        {
            OnEnable();            // Update starts the analysis again
            moveStarted = false;   // endgame: ask again for the move that was still open
        }
    }

    // During an opening training the analysis is not visible
    private bool paused;
    public void Pause(bool on)
    {
        if (paused == on) return;
        paused = on;
        if (on) SendCommand("stop");
        else if (board.gameController.stockFishActive && !opponentMode) DrawStockFishArrows(board.currentGame.playedMoves);
    }

    void OnDisable()
    {
        if (engineProcess == null) return;
        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            engineProcess.Call("stop");
#else
            engineInput = null;
            if (!engineProcess.HasExited) engineProcess.Kill();
#endif
        }
        catch (Exception) { /* Prozess war schon beendet */ }
        engineProcess.Dispose();
        engineProcess = null;
    }

    // Windows (Editor/Video-Aufnahmen): Engine aus StreamingAssets.
    // Android: Programme dürfen nur aus dem Native-Library-Ordner der App gestartet werden. Dorthin legt Android
    // die libstockfish.so aus Assets/Plugins/Android bei der Installation (siehe Editor/StockfishAndroidBuild.cs).
    private static string EnginePath()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var appInfo = activity.Call<AndroidJavaObject>("getApplicationInfo");
        return Path.Combine(appInfo.Get<string>("nativeLibraryDir"), "libstockfish.so");
#else
        return Path.Combine(Application.streamingAssetsPath, "stockfishes/stockfish_windows/stockfish/stockfish-windows-x86-64-avx2.exe");
#endif
    }

    void Update()
    {
        // v72 Design: Pille zeigt auch bei ausgeschalteter Engine die eingestellte Linienzahl (vorher eingebrannter Platzhalter „3 Lines“) – nur Text
        if (statusLabel != null && AnzeigeLinien() != angezeigteLinien) UpdateStatusLabel();
        if (moveCallback != null) { ReadOpponentMove(); return; }
        if (board.gameController.stockFishActive && !opponentMode)
        {

            if (currentArrowCount != GameManager.instance.settings.engineArrowCount || currentCores != GameManager.instance.settings.EngineCores)
            {
                ChangeSettings();
            }
            string currentOutput = ReadOutput();

            if (!string.IsNullOrEmpty(currentOutput))
            {
                bool needsUpdate = false;
                string[] lines = currentOutput.Split('\n');

                foreach (string line in lines)
                {
                    // Nur Android: Engine ist von selbst beendet worden → Code anzeigen statt still nichts zu tun
                    if (line.StartsWith("engine exited ")) { engineName = Lang.T("Engine stopped ({0})", line.Substring(14).Trim()); UpdateStatusLabel(); continue; }
                    if (line.StartsWith("id name "))
                    {
                        // "Stockfish 17.1" → "Stockfish 17"
                        string[] teile = line.Substring(8).Trim().Split(' ');
                        engineName = teile.Length > 1 ? teile[0] + " " + teile[1].Split('.')[0] : teile[0];
                        UpdateStatusLabel();
                        continue;
                    }
                    if (IsOutdated(line)) continue;
                    // v75 Design: Partieende – Stockfish meldet „info depth 0 score mate 0“ (Matt) bzw. „score cp 0“ (Patt) und „bestmove (none)“.
                    // Vorher blieb die alte Analyse stehen; jetzt zeigt die erste Zeile „Checkmate“/„Stalemate“ (nur Anzeige).
                    if (line.StartsWith("info depth 0")) { endZustand = line.Contains("score mate 0") ? 1 : 2; ZeigeEnde(); continue; }   // bei „go infinite“ kommt bestmove erst nach „stop“
                    if (line.StartsWith("bestmove (none)")) { ZeigeEnde(); continue; }
                    // Only process valid UCI info lines that contain principal variations
                    if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("info") || !line.Contains(" pv "))
                        continue;

                    int multiPvIndex = GetMultiPvRank(line);
                    string firstMoveOfLine = GetFirstMoveFromInfo(line);
                    string score = GetScoreFromInfo(line); // NEU: Score auslesen

                    if (multiPvIndex > 0 && !string.IsNullOrEmpty(firstMoveOfLine))
                    {
                        currentTopMoves[multiPvIndex] = firstMoveOfLine;
                        currentEvals[multiPvIndex] = score; // NEU: Score speichern
                        currentDepths[multiPvIndex] = GetIntAfter(line, "depth");

                        int pvIndex = line.IndexOf(" pv ");
                        currentPvTexts[multiPvIndex] = line.Substring(pvIndex + 4).Trim();

                        needsUpdate = true;
                    }
                }

                if (needsUpdate)
                {
                    UpdateArrows();
                    UpdateText(); // Use the new method
                    UpdateEngineBar();
                }
            }


        }
    }
    // Hier holen wir die Daten sicher in den Main-Thread von Unity
    private string ReadOutput()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return engineProcess != null ? engineProcess.Call<string>("read") : "";
#else
        lock (lockObject)
        {
            string output = outputBuffer.ToString();
            outputBuffer.Clear();
            return output;
        }
#endif
    }
    private void UpdateEngineBar()
{
    if (currentEvals.ContainsKey(1))
    {
        string evalString = currentEvals[1];
        long fillValue = 0;

        if (evalString.Contains("M"))
        {
            fillValue = evalString.StartsWith("-") ? -1000 : 1000;
        }
        else
        {
            string cleanEval = evalString.Replace("+", "").Replace(",", ".");

            if (float.TryParse(cleanEval, NumberStyles.Any, CultureInfo.InvariantCulture, out float floatEval))
            {
                fillValue = (long)(floatEval * 100);
            }
        }

        engineBarSliderController.SetFillStand(fillValue);
    }
}
    private void UpdateText()
    {
        int maxLines = Mathf.Min(currentArrowCount, evalLines.Length);

        for (int i = 0; i < maxLines; i++)
        {
            int rank = i + 1;
            if (currentPvTexts.ContainsKey(rank) && currentEvals.ContainsKey(rank))
            {
                // 08.12. Design: Bewertung als Badge links, Züge in SAN mit Zugnummern, Tiefe rechts
                string ev = currentEvals[rank];
                string moves = analysedBoard != null
                    ? UciZuSan.Zeile(analysedBoard, whiteToMove, moveNumber, currentPvTexts[rank], 8)
                    : currentPvTexts[rank];
                Transform zeile = evalLines[i].transform.parent;
                TMP_Text evalText = zeile.Find("Eval/Text")?.GetComponent<TMP_Text>();
                TMP_Text depthText = zeile.Find("Depth")?.GetComponent<TMP_Text>();
                if (evalText != null)
                {
                    evalText.text = ev.StartsWith("-M") ? "#-" + ev.Substring(2) : ev.Replace("M", "#").Replace(",", ".");   // v68 Design: Matt wie üblich „#-1“ statt „-#1“ (nur Text)   // 08.12.: Dezimalpunkt wie im Schach üblich (unabhängig von der Systemsprache)
                    evalLines[i].text = moves;
                }
                else
                {
                    evalLines[i].richText = true;
                    evalLines[i].text = $"<b>{ev}</b>   {moves}";
                }
                if (depthText != null)
                    depthText.text = ev.Contains("M") ? "<size=72%><cspace=0.12em>" + Lang.T("MATE") + "</cspace></size>"   // v68 Design: bei Matt meldet Stockfish Fantasietiefen (245) – stattdessen „MATE“ (nur Text)
                        : currentDepths.TryGetValue(rank, out int d) && d > 0 ? "<size=72%><cspace=0.12em>" + Lang.T("DEPTH") + "</cspace></size>  " + d : "";   // 08.12.: Kapitälchen-Optik statt Debug-Look
            }
        }
    }
    private void UpdateStatusLabel()
    {
        if (statusLabel == null) return;
        int n = AnzeigeLinien();
        angezeigteLinien = n;
        if (engineProcess == null) { statusLabel.text = engineName; return; }   // Engine nicht verfügbar
        statusLabel.text = $"{engineName} · {n} {Lang.T(n == 1 ? "Line" : "Lines")}";
    }
    private int angezeigteLinien = -1;
    private void Start() { Lang.Changed += UpdateStatusLabel; }
    private void OnDestroy() { Lang.Changed -= UpdateStatusLabel; }
    private int endZustand = 0;   // v75: 0 = läuft, 1 = Matt, 2 = Patt
    public bool PartieEnde => endZustand != 0;   // v76: für die Anzeige (Chevron weg, Zeile nicht antippbar)
    // v75 Design: Partieende in den Engine-Zeilen anzeigen (nur Text und Balken, keine Spiellogik)
    private void ZeigeEnde()
    {
        if (endZustand == 0 || evalLines == null || evalLines.Length == 0) return;
        bool matt = endZustand == 1;
        for (int i = 0; i < evalLines.Length; i++)
        {
            Transform zeile = evalLines[i].transform.parent;
            TMP_Text evalText = zeile.Find("Eval/Text")?.GetComponent<TMP_Text>();
            TMP_Text depthText = zeile.Find("Depth")?.GetComponent<TMP_Text>();
            if (i == 0)
            {
                if (evalText != null) evalText.text = matt ? "#" : "½";
                evalLines[i].text = Lang.T(matt ? (whiteToMove ? "Checkmate · Black wins" : "Checkmate · White wins") : "Stalemate · Draw");
                if (depthText != null) depthText.text = "";
            }
            else ClearLine(i);
        }
        if (engineBarSliderController != null) engineBarSliderController.SetFillStand(matt ? (whiteToMove ? -1000 : 1000) : 0);
    }
    private void ClearLine(int i)
    {
        Transform zeile = evalLines[i].transform.parent;
        TMP_Text evalText = zeile.Find("Eval/Text")?.GetComponent<TMP_Text>();
        TMP_Text depthText = zeile.Find("Depth")?.GetComponent<TMP_Text>();
        evalLines[i].text = "";
        if (evalText != null) evalText.text = "";
        if (depthText != null) depthText.text = "";
    }
    // v72: Einstellung ist die Quelle (MultiPV 0 rechnet Stockfish als 1) – nur für die Anzeige
    private int AnzeigeLinien()
    {
        int n = GameManager.instance != null ? GameManager.instance.settings.engineArrowCount : currentArrowCount;
        return Mathf.Max(1, n);
    }
    private int GetIntAfter(string line, string key)
    {
        string[] parts = line.Split(' ');
        for (int i = 0; i < parts.Length - 1; i++)
            if (parts[i] == key && int.TryParse(parts[i + 1], out int v)) return v;
        return 0;
    }
    private void UpdateArrows()
    {
        drawOnBoard.arrow.ClearArrows(1);

        foreach (var kvp in currentTopMoves)
        {
            string move = kvp.Value;
            if (move.Length >= 4)
            {
                string from = move.Substring(0, 2);
                string to = move.Substring(2, 2);

                int fromIndex = BoardUtil.StringToIndex(from);
                int toIndex = BoardUtil.StringToIndex(to);

                drawOnBoard.drawArrow(fromIndex, toIndex, 1);
            }
        }
    }
    private string GetScoreFromInfo(string line)
    {
        string[] parts = line.Split(' ');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == "score" && i + 2 < parts.Length)
            {
                string type = parts[i + 1];
                string valStr = parts[i + 2];

                if (type == "cp" && int.TryParse(valStr, out int cp))
                {
                    // UCI meldet aus Sicht der Seite am Zug → für Anzeige und Balken auf Weiß-Sicht drehen
                    if (!whiteToMove) cp = -cp;
                    float eval = cp / 100f;
                    return (eval > 0 ? "+" : "") + eval.ToString("0.00");
                }
                else if (type == "mate" && int.TryParse(valStr, out int mate))
                {
                    if (!whiteToMove) mate = -mate;
                    return mate < 0 ? "-M" + (-mate) : "M" + mate;
                }
            }
        }
        return "0.00";
    }
    private int GetMultiPvRank(string line)
    {
        string[] parts = line.Split(' ');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == "multipv" && i + 1 < parts.Length)
            {
                if (int.TryParse(parts[i + 1], out int rank))
                {
                    return rank;
                }
            }
        }
        return 1;
    }

    private string GetFirstMoveFromInfo(string line)
    {
        int pvIndex = line.IndexOf(" pv ");
        if (pvIndex != -1)
        {
            string pvPart = line.Substring(pvIndex + 4).Trim();
            string[] moves = pvPart.Split(' ');
            if (moves.Length > 0)
            {
                return moves[0];
            }
        }
        return null;
    }
    public void SendCommand(string command)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        engineProcess?.Call("send", command);
#else
        if (engineInput != null)
        {
            engineInput.WriteLine(command);
        }
#endif
    }

    public void SetActive(bool active)
    {
        if (active)
        {
            DrawStockFishArrows(board.currentGame.playedMoves);
        }
        else SendCommand("stop");   // otherwise it keeps calculating
        board.gameController.stockFishActive = active;
    }
}
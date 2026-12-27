using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// 09.12.: Eröffnungen als PGN sichern und wieder einlesen (Zwischenablage im AppMenue).
// Export: der ganze Baum mit Varianten in Klammern. Import: PGN mit Varianten → eine Eröffnung pro Partie.
// Gerechnet wird auf einem Hilfsbrett (Board im Hauptmenü), damit SAN ↔ Zug die normalen Spielregeln nutzt.
// Eigene Kopfzeilen: [Side "White|Black"] (Seite) und [StartPly "N"] (die ersten N Halbzüge sind die Startstellung).
public static class PgnWerkzeug
{
    // ---------- Export ----------

    public static string Export(IEnumerable<Opening> openings, Board brett)
    {
        var sb = new StringBuilder();
        foreach (Opening o in openings)
        {
            sb.Append("[Event \"").Append(o.name.Replace("\"", "'")).Append("\"]\n");
            sb.Append("[Site \"Repertoire Forge\"]\n");
            sb.Append("[Side \"").Append(o.color ? "White" : "Black").Append("\"]\n");
            if (o.moves.Count > 0) sb.Append("[StartPly \"").Append(o.moves.Count).Append("\"]\n");
            sb.Append("[Result \"*\"]\n\n");

            brett.ResetBoard(true);
            var zuege = new StringBuilder();
            Schreiben(o.rootNode, brett, zuege, true);
            sb.Append(zuege.ToString().Trim()).Append(" *\n\n");
        }
        brett.ResetBoard(true);
        return sb.ToString();
    }

    // Hauptzug, dann Alternativen in Klammern, dann geht es mit dem Hauptzug weiter (PGN-Standard)
    static void Schreiben(Node knoten, Board brett, StringBuilder sb, bool nummerZeigen)
    {
        if (knoten.children == null || knoten.children.Count == 0) return;
        Node haupt = knoten.children[0];
        sb.Append(Zug(haupt, brett, nummerZeigen));
        brett.UndoMove(true, false);

        for (int i = 1; i < knoten.children.Count; i++)
        {
            Node alt = knoten.children[i];
            sb.Append(" (").Append(Zug(alt, brett, true).TrimStart());
            Schreiben(alt, brett, sb, false);
            brett.UndoMove(true, false);
            sb.Append(")");
        }

        brett.DoMove(haupt.move, true, false);
        Schreiben(haupt, brett, sb, knoten.children.Count > 1);
        brett.UndoMove(true, false);
    }

    // führt den Zug aus (bleibt ausgeführt) und liefert " 3. Nf3" bzw. " 3... Nc6" bzw. " Nc6"
    static string Zug(Node n, Board brett, bool nummerZeigen)
    {
        int ply = brett.currentGame.playedMoves.Count;
        bool weiss = ply % 2 == 0;
        brett.DoMove(n.move, true, false);
        string san = SAN_Handler.MoveToSAN(brett, brett.currentGame.playedMoves.Last());
        string nr = (ply / 2 + 1).ToString();
        if (weiss) return " " + nr + ". " + san;
        return nummerZeigen ? " " + nr + "... " + san : " " + san;
    }

    // ---------- Import ----------

    class PKnoten { public string san; public PKnoten eltern; public List<PKnoten> kinder = new(); }
    class Partie { public Dictionary<string, string> kopf = new(); public PKnoten wurzel = new(); }

    static readonly Regex Token = new Regex(@"\[[^\]]*\]|\{[^}]*\}|;[^\n]*|\(|\)|\$\d+|1-0|0-1|1/2-1/2|\*|[^\s(){}\[\];]+");
    static readonly Regex Kopf = new Regex("^\\[(\\w+)\\s+\"(.*)\"\\]$");

    /// <summary>Liest PGN-Text. Liefert die neuen Eröffnungen (noch nicht gespeichert – SaveGame macht der Aufrufer) und wie viele Züge
    /// nicht lesbar waren. eindeutig: macht den Namen eindeutig, BEVOR die Eröffnung angelegt wird (der Konstruktor speichert schon →
    /// ein doppelter Name würde eine bestehende Datei überschreiben).</summary>
    public static List<Opening> Import(string text, Board brett, System.Func<string, string> eindeutig, out int fehler)
    {
        fehler = 0;
        var ergebnis = new List<Opening>();
        foreach (Partie p in Lesen(text ?? ""))
        {
            if (p.wurzel.kinder.Count == 0) continue;
            string name = p.kopf.TryGetValue("Event", out var ev) && ev.Trim() != "" && ev != "?" ? ev.Trim() : Lang.T("Imported opening");
            bool weiss = !(p.kopf.TryGetValue("Side", out var seite) && seite.ToLower().StartsWith("b"));
            int startPly = p.kopf.TryGetValue("StartPly", out var sp) && int.TryParse(sp, out var n) ? n : 0;

            var linien = new List<List<Move>>();
            brett.ResetBoard(true);
            Sammeln(p.wurzel, brett, new List<Move>(), linien, ref fehler);
            brett.ResetBoard(true);
            if (linien.Count == 0) continue;

            // Startstellung = die ersten StartPly Halbzüge der Hauptlinie (nur wenn die Hauptlinie so lang ist)
            var start = new List<Move>();
            if (startPly > 0 && linien[0].Count >= startPly) start = linien[0].Take(startPly).ToList();

            var o = new Opening(eindeutig(name), weiss, null, start);
            foreach (var l in linien) o.Add(l, false);
            ergebnis.Add(o);
        }
        return ergebnis;
    }

    static void Sammeln(PKnoten k, Board brett, List<Move> pfad, List<List<Move>> linien, ref int fehler)
    {
        foreach (PKnoten kind in k.kinder)
        {
            if (!SanAusfuehren(brett, kind.san)) { fehler++; continue; }
            pfad.Add(brett.currentGame.playedMoves.Last());
            int vorher = linien.Count;
            Sammeln(kind, brett, pfad, linien, ref fehler);
            if (linien.Count == vorher) linien.Add(new List<Move>(pfad));   // Ende der Linie, auch wenn der nächste Zug nicht lesbar war
            pfad.RemoveAt(pfad.Count - 1);
            brett.UndoMove(true, false);
        }
    }

    static readonly Regex Zielfeld = new Regex("[a-h][1-8]");

    // SAN → Zug: probiert die legalen Züge aufs Zielfeld und vergleicht ihre SAN (gleicher Erzeuger wie beim Export).
    // Führt den gefundenen Zug aus. (SAN_Handler.SANToMove findet in dieser Version keine Züge.)
    static bool SanAusfuehren(Board brett, string san)
    {
        string soll = Norm(san);
        bool rochade = soll.StartsWith("O-O");
        int ziel = -1;
        if (!rochade)
        {
            var treffer = Zielfeld.Matches(soll);
            if (treffer.Count == 0) return false;
            ziel = BoardUtil.StringToIndex(treffer[treffer.Count - 1].Value);
        }
        bool weissAmZug = brett.currentGame.playerDatas[brett.currentGame.currentPlayer].color;
        for (int i = 0; i < 64; i++)
        {
            var figur = brett.fields[i].piece;
            if (figur == null || figur.color != weissAmZug) continue;
            if (rochade && figur.pieceChar != 'K') continue;
            string von = BoardUtil.IndexToString(i);
            foreach (var m in brett.GetPossible(von, false))
            {
                if (!rochade && m.x != ziel) continue;
                int[] regeln = m.y == 4 ? new[] { 5, 6, 7, 8 } : new[] { m.y };   // 4 = Umwandlung → Q, N, R, B
                foreach (int regel in regeln)
                {
                    if (!brett.DoMove(regel, von, BoardUtil.IndexToString(m.x), true, false)) continue;
                    if (Passt(soll, Norm(SAN_Handler.MoveToSAN(brett, brett.currentGame.playedMoves.Last())), von)) return true;
                    brett.UndoMove(true, false);
                }
            }
        }
        return false;
    }

    static readonly Regex Genau = new Regex("^([NBRQK])([a-h]?[1-8]?)x?[a-h][1-8]$");

    // Manche Programme schreiben das Startfeld dazu, obwohl es nicht nötig ist: "Ngf3" statt "Nf3"
    static bool Passt(string soll, string san, string von)
    {
        if (soll == san) return true;
        Match m = Genau.Match(soll);
        return m.Success && m.Groups[2].Value != "" && m.Groups[1].Value[0] == san[0] && m.Groups[2].Value.All(c => von.Contains(c));
    }

    static string Norm(string san) => san.Replace("e.p.", "").Replace("=", "").Replace("0-0-0", "O-O-O").Replace("0-0", "O-O").TrimEnd('+', '#', '!', '?');

    static List<Partie> Lesen(string text)
    {
        var partien = new List<Partie>();
        Partie p = null;
        PKnoten aktuell = null, letzter = null;
        var stapel = new Stack<(PKnoten, PKnoten)>();
        bool zuegeGesehen = false;

        void Neu() { p = new Partie(); partien.Add(p); aktuell = p.wurzel; letzter = null; stapel.Clear(); zuegeGesehen = false; }

        foreach (Match m in Token.Matches(text))
        {
            string t = m.Value;
            if (t.StartsWith("{") || t.StartsWith(";") || t.StartsWith("$")) continue;
            if (t.StartsWith("["))
            {
                if (p == null || zuegeGesehen) Neu();
                var km = Kopf.Match(t);
                if (km.Success) p.kopf[km.Groups[1].Value] = km.Groups[2].Value;
                continue;
            }
            if (t == "1-0" || t == "0-1" || t == "1/2-1/2" || t == "*") { if (p != null) zuegeGesehen = true; p = null; continue; }
            if (p == null) Neu();
            if (t == "(")
            {
                stapel.Push((aktuell, letzter));
                if (letzter != null) aktuell = letzter.eltern;   // Variante = Alternative zum letzten Zug
                continue;
            }
            if (t == ")") { if (stapel.Count > 0) (aktuell, letzter) = stapel.Pop(); continue; }

            string san = Regex.Replace(t, @"^\d+\.+", "");   // "12.Nf3" / "12...Nf3" / "12."
            san = san.TrimEnd('!', '?', '+', '#').Replace("0-0-0", "O-O-O").Replace("0-0", "O-O");
            if (san == "" || char.IsDigit(san[0])) continue;
            if (!san.StartsWith("O-O") && !Zielfeld.IsMatch(san)) continue;   // "e.p.", "N" (Neuerung) usw. sind keine Züge

            var neu = new PKnoten { san = san, eltern = aktuell };
            aktuell.kinder.Add(neu);
            letzter = neu; aktuell = neu; zuegeGesehen = true;
        }
        return partien;
    }
}

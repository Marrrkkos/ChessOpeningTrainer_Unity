// 08.12. Design: Stockfish-Hauptvariante (UCI, z. B. "e2e4 e7e5 g1f3") als lesbare SAN-Zeile ("1. e4 e5 2. Nf3").
// Eigenes kleines Brett-Modell, damit das echte Board nicht verändert wird.
// Vereinfachung: Fesselungen werden bei der Eindeutigkeit (Nbd2/Rae1) nicht geprüft – für die Anzeige reicht das.
using System.Collections.Generic;
using System.Text;

public static class UciZuSan
{
    // Brett: Index 0 = a8 … 63 = h1 (wie BoardUtil). Großbuchstabe = Weiß, Kleinbuchstabe = Schwarz, '.' = leer
    public static char[] BrettAus(Board board)
    {
        var b = new char[64];
        for (int i = 0; i < 64; i++) b[i] = '.';
        for (int i = 0; i < 64 && i < board.fields.Length; i++)
        {
            var p = board.fields[i] != null ? board.fields[i].piece : null;
            if (p != null) b[i] = p.color ? char.ToUpper(p.pieceChar) : char.ToLower(p.pieceChar);
        }
        return b;
    }

    /// <summary>Wandelt bis zu maxHalbzuege UCI-Züge in SAN mit Zugnummern um.</summary>
    public static string Zeile(char[] start, bool weissAmZug, int zugNummer, string uciZuege, int maxHalbzuege)
    {
        var b = (char[])start.Clone();
        var sb = new StringBuilder();
        string[] zuege = uciZuege.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        bool weiss = weissAmZug;
        for (int n = 0; n < zuege.Length && n < maxHalbzuege; n++)
        {
            string u = zuege[n];
            if (u.Length < 4) break;
            if (weiss) sb.Append(zugNummer).Append(". ");
            else if (n == 0) sb.Append(zugNummer).Append("... ");
            string san = Zug(b, u, weiss);
            if (san == null) break;
            sb.Append(san).Append(' ');
            if (!weiss) zugNummer++;
            weiss = !weiss;
        }
        return sb.ToString().TrimEnd();
    }

    static int Idx(string feld) => (7 - (feld[1] - '1')) * 8 + (feld[0] - 'a');
    static string Feld(int i) => ((char)('a' + i % 8)).ToString() + (char)('1' + (7 - i / 8));

    // führt den Zug auf b aus und gibt SAN zurück
    static string Zug(char[] b, string u, bool weiss)
    {
        int von = Idx(u.Substring(0, 2)), nach = Idx(u.Substring(2, 2));
        char figur = b[von];
        if (figur == '.') return null;
        char typ = char.ToUpper(figur);
        bool schlag = b[nach] != '.';
        string san;

        if (typ == 'K' && System.Math.Abs(nach % 8 - von % 8) == 2)
        {
            san = nach % 8 == 6 ? "O-O" : "O-O-O";
            int turmVon = nach % 8 == 6 ? von + 3 : von - 4, turmNach = nach % 8 == 6 ? von + 1 : von - 1;
            b[turmNach] = b[turmVon]; b[turmVon] = '.';
            b[nach] = figur; b[von] = '.';
        }
        else
        {
            bool enPassant = typ == 'P' && von % 8 != nach % 8 && !schlag;
            schlag |= enPassant;
            var sb = new StringBuilder();
            if (typ == 'P') { if (schlag) sb.Append((char)('a' + von % 8)); }
            else { sb.Append(typ); sb.Append(Eindeutig(b, von, nach, figur)); }
            if (schlag) sb.Append('x');
            sb.Append(Feld(nach));
            char umw = u.Length >= 5 ? char.ToUpper(u[4]) : '\0';
            if (umw != '\0') sb.Append('=').Append(umw);
            if (enPassant) b[nach + (weiss ? 8 : -8)] = '.';
            b[nach] = umw != '\0' ? (weiss ? umw : char.ToLower(umw)) : figur; b[von] = '.';
            san = sb.ToString();
        }
        // Schach?
        char gegnerKoenig = weiss ? 'k' : 'K';
        int k = System.Array.IndexOf(b, gegnerKoenig);
        if (k >= 0 && Angegriffen(b, k, weiss)) san += "+";
        return san;
    }

    static string Eindeutig(char[] b, int von, int nach, char figur)
    {
        var andere = new List<int>();
        for (int i = 0; i < 64; i++) if (i != von && b[i] == figur && Erreicht(b, i, nach)) andere.Add(i);
        if (andere.Count == 0) return "";
        bool gleicheLinie = false, gleicheReihe = false;
        foreach (int i in andere) { if (i % 8 == von % 8) gleicheLinie = true; if (i / 8 == von / 8) gleicheReihe = true; }
        if (!gleicheLinie) return ((char)('a' + von % 8)).ToString();
        if (!gleicheReihe) return ((char)('1' + (7 - von / 8))).ToString();
        return Feld(von);
    }

    // kann die Figur auf von das Feld nach erreichen/angreifen (Bauern: nur schlagen)?
    static bool Erreicht(char[] b, int von, int nach)
    {
        char f = b[von]; char t = char.ToUpper(f); bool weiss = char.IsUpper(f);
        int dx = nach % 8 - von % 8, dy = nach / 8 - von / 8;
        int ax = System.Math.Abs(dx), ay = System.Math.Abs(dy);
        switch (t)
        {
            case 'P': return ax == 1 && dy == (weiss ? -1 : 1);
            case 'N': return (ax == 1 && ay == 2) || (ax == 2 && ay == 1);
            case 'K': return ax <= 1 && ay <= 1 && (ax + ay) > 0;
            case 'R': return (dx == 0 || dy == 0) && Frei(b, von, nach);
            case 'B': return ax == ay && ax > 0 && Frei(b, von, nach);
            case 'Q': return (dx == 0 || dy == 0 || ax == ay) && (ax + ay) > 0 && Frei(b, von, nach);
        }
        return false;
    }

    static bool Frei(char[] b, int von, int nach)
    {
        int sx = System.Math.Sign(nach % 8 - von % 8), sy = System.Math.Sign(nach / 8 - von / 8);
        int x = von % 8 + sx, y = von / 8 + sy;
        while (x != nach % 8 || y != nach / 8) { if (b[y * 8 + x] != '.') return false; x += sx; y += sy; }
        return true;
    }

    static bool Angegriffen(char[] b, int feld, bool vonWeiss)
    {
        for (int i = 0; i < 64; i++)
            if (b[i] != '.' && char.IsUpper(b[i]) == vonWeiss && Erreicht(b, i, feld)) return true;
        return false;
    }
}

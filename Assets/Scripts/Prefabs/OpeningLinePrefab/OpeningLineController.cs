using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OpeningLineController : MonoBehaviour
{
    public OpeningSliderController openingSliderController;
    public TMP_Text sanText;
    public TMP_Text gamesText;   // 08.12. Design: "54.2k games"
    private string uci = "";
    public string Uci => uci;   // v66 Design: nur lesend (Zeilen-Hervorhebung)
    public void SetMove(string uci, string san, float whiteWin, float draw, float blackWin)
    {
        sanText.text = san;
        openingSliderController.UpdateSliderColor(whiteWin, draw, blackWin);
        this.uci = uci;
    }

    public void SetMove(string uci, string san, float whiteWin, float draw, float blackWin, long games)
    {
        SetMove(uci, san, whiteWin, draw, blackWin);
        if (gamesText == null) { var t = transform.Find("HorizontalLayoutGroup/GamesText"); if (t) gamesText = t.GetComponent<TMP_Text>(); }
        if (gamesText != null) gamesText.text = Lang.T("{0} games", KurzZahl(games));
    }

    static string KurzZahl(long n)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (n >= 1000000) return (n / 1000000f).ToString(n >= 10000000 ? "0" : "0.0", ci) + "M";
        if (n >= 1000) return (n / 1000f).ToString(n >= 100000 ? "0" : "0.0", ci) + "k";
        return n.ToString(ci);
    }


    public void DrawOpeningArrow()
    {
        string from = uci.Substring(0, 2);
        string to = uci.Substring(2, 2);
        ChessBoardSceneManager.instance.board.drawOnBoard.drawArrow(BoardUtil.StringToIndex(from), BoardUtil.StringToIndex(to), 2);
    }
}
   
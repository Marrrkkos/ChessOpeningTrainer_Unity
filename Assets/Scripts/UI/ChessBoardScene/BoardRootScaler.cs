using UnityEngine;
using UnityEngine.UI;

public class BoardRootScaler : MonoBehaviour
{
    [Header("General")]
    public RectTransform canvas;
    public RectTransform content;
    
    [Header("Main Board")]
    public BoardScaler boardScaler;
    public RectTransform boardRect;
    public RectTransform engineSliderRect;
    public RectTransform controlButtons;
    public RectTransform rotateButton;

    [Header("Main Scene")]

    public RectTransform top;
    public RectTransform bot;


    private float boardEngineSize;
    private float boardTrainingSize;
    private float engineBarWidth;

    // 08.12. Design: festes 9:16-Layout (FestesFormat) – schmaler Rand, Brett so groß wie möglich.
    // Höhen in Canvas-Einheiten (Canvas = 1080x1920). Kopfbereich-Höhen müssen zu DesignBoost.BrettAnsicht passen.
    public const float Rand = 24f, RandOben = 36f, RandUnten = 36f, Abstand = 22f;   // 22: Platz für den Holzrahmen (9 px) ums Brett
    public const float KopfZeile = 100f, EngineZeile = 72f, EngineAbstand = 10f, AktionsZeile = 84f, TopAbstand = 12f;
    public const float BalkenBreite = 24f, BalkenAbstand = 6f, NavHoehe = 84f, NavAbstand = 14f, NavKachel = 116f;
    public const float DbZeile = 50f;   // 08.12. spät: Zeilenhöhe der Datenbank-Karte (vorher 64 -> dritte Zeile angeschnitten)
    public static float TopHoehe => KopfZeile + TopAbstand + (3 * EngineZeile + 2 * EngineAbstand) + TopAbstand + AktionsZeile;

    void Start()
    {
        PickContentSize();
        float w = content.sizeDelta.x;

        // Brett nimmt die ganze Breite minus Bewertungsbalken; durch 8 teilbar, damit die Felder scharf bleiben
        engineBarWidth = BalkenBreite;
        boardEngineSize = Mathf.Floor((w - BalkenBreite - BalkenAbstand) / 8f) * 8f;
        boardTrainingSize = boardEngineSize;
        float balkenX = boardEngineSize + BalkenAbstand;   // 08.12. spät: Balken sitzt mit im Holzrahmen, getrennt durch die dunkle Innenleiste

        top.sizeDelta = new Vector2(w, TopHoehe);
        top.localPosition = Vector2.zero;

        float brettY = TopHoehe + Abstand;
        boardScaler.ScaleBoard(boardEngineSize);
        boardRect.sizeDelta = new Vector2(boardEngineSize, boardEngineSize);
        bool gedreht = boardScaler.board != null && boardScaler.board.rotation;
        boardRect.localEulerAngles = Vector3.zero;
        boardRect.localPosition = new Vector2(0, -brettY);
        if (gedreht) boardScaler.SetRotation(true);   // v41: Drehung nach dem Layout um die Mitte neu anwenden

        engineSliderRect.pivot = new Vector2(0, 1);
        engineSliderRect.sizeDelta = new Vector2(BalkenBreite, boardEngineSize);
        engineSliderRect.localPosition = new Vector2(balkenX, -brettY);
        RahmenUmBrettUndBalken(brettY);

        // Navigation (Referenz): Drehen als quadratische Kachel links, die vier Pfeile kompakt in der Mitte
        float navY = brettY + boardEngineSize + Abstand;
        rotateButton.pivot = new Vector2(0, 1);
        rotateButton.sizeDelta = new Vector2(NavHoehe, NavHoehe);
        rotateButton.localPosition = new Vector2(0, -navY);

        var fitter = controlButtons.GetComponent<AspectRatioFitter>(); if (fitter) fitter.enabled = false;
        var reihe = controlButtons.GetComponent<HorizontalLayoutGroup>(); if (reihe) reihe.spacing = NavAbstand;
        // v38: Pfeilgruppe füllt die Zeile von der Drehen-Kachel bis zur rechten Kante (vorher mittig, rechts 280 px Loch)
        float reiheX = NavHoehe + NavAbstand;
        float reiheBreite = w - reiheX;
        controlButtons.pivot = new Vector2(0, 1);
        controlButtons.sizeDelta = new Vector2(reiheBreite, NavHoehe);
        controlButtons.localPosition = new Vector2(reiheX, -navY);

        // Datenbank-Karte bekommt den Rest
        float botY = navY + NavHoehe + Abstand;
        bot.localPosition = new Vector2(0, -botY);
        bot.sizeDelta = new Vector2(w, Mathf.Max(0, content.sizeDelta.y - botY));

        if (Breitbild.Aktiv) Breitbild.BrettAnsicht(this);   // PC version
    }

    // 08.12. spät: Ein gemeinsamer Holzrahmen um Brett + Bewertungsbalken. Der Rahmen des Brett-Prefabs (für die anderen Bretter
    // gedacht) wird hier ausgeblendet und als Geschwister kopiert – nicht als Kind des Bretts, weil das Brett beim Drehen rotiert.
    static readonly string[] RahmenTeile = { "BrettSchatten", "BrettRahmenAussen", "BrettRahmenInnen" };
    private void RahmenUmBrettUndBalken(float brettY)
    {
        var brett = boardScaler.board.transform;
        var gruppe = content.Find("BrettRahmen") as RectTransform;
        if (gruppe == null)
        {
            gruppe = new GameObject("BrettRahmen", typeof(RectTransform)).GetComponent<RectTransform>();
            gruppe.SetParent(content, false);
            foreach (var n in RahmenTeile)
            {
                var alt = brett.Find(n); if (alt == null) continue;
                var kopie = Instantiate(alt.gameObject, gruppe, false); kopie.name = n; kopie.SetActive(true);
            }
        }
        foreach (var n in RahmenTeile) { var alt = brett.Find(n); if (alt) alt.gameObject.SetActive(false); }
        gruppe.SetAsFirstSibling();
        gruppe.anchorMin = boardRect.anchorMin; gruppe.anchorMax = boardRect.anchorMax; gruppe.pivot = new Vector2(0, 1);
        gruppe.sizeDelta = new Vector2(boardEngineSize + BalkenAbstand + BalkenBreite, boardEngineSize);
        gruppe.localPosition = new Vector2(0, -brettY);
    }

    private void PickContentSize()
    {
        // feste Breite, schmaler Rand links/rechts. Bewusst nicht canvas.sizeDelta: beim ersten Frame ist die Canvas
        // noch auf den ganzen Bildschirm gerechnet (vor den FestesFormat-Rändern) → Inhalt wäre zu schmal.
        content.sizeDelta = new Vector2(FestesFormat.Breite - 2 * Rand, FestesFormat.Hoehe - RandOben - RandUnten);
        content.localPosition = new Vector2(Rand, -RandOben);
    }
    public void SetEngineSetUp()
    {
        boardScaler.ScaleBoard(boardEngineSize);
        boardRect.localPosition = new Vector2(-engineBarWidth/2, 0);
    }
    public void SetNoEngineSetUp()
    {
        boardScaler.ScaleBoard(boardTrainingSize);
        boardRect.localPosition = new Vector2(0, 0);
    }
}

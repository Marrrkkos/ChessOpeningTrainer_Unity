using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;


public class BoardPreview: MonoBehaviour
{
    public RawImage openingPreview;
    public TMP_Text openingName;
    public UISquircle color;
    public TMP_Text sizeText;
    private Opening opening;
    public void LoadOpening(Opening opening)
    {
        this.opening = opening;
        openingName.text = opening.name;
        openingPreview.texture = opening.startPos;
        color.color = opening.color ? Color.white : Color.black;
        ShowSize();
    }
    // Auch beim Zurückkommen vom Brett: dort können Linien dazugekommen oder gelöscht worden sein
    private void OnEnable() { if (opening != null) ShowSize(); }
    private void ShowSize() { sizeText.text = opening.GetNodeLeafSize(opening.rootNode).ToString(); }   // 09.12.: real number of lines (was a fixed "200")
    public void ShowDelete()
    {
        MainSceneManager.instance.sureDelete.SetOpeninig(opening);
        MainSceneManager.instance.sureDelete.gameObject.SetActive(true);
    }
    // 09.12.: Stift auf der Karte → Umbenennen-Sheet (AppMenue)
    public void ShowRename()
    {
        if (AppMenue.instance != null) AppMenue.instance.UmbenennenOeffnen(opening);
    }
    public void GetOpening()
    {
        GameManager.instance.selcetedOpening = opening;
        GameManager.instance.selectedMode = "Opening";
        GameManager.instance.sceneSwitcher.Switch();
    }
}
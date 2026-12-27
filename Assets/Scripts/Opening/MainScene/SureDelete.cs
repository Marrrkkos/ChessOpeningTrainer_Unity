using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SureDelete: MonoBehaviour
{
    public BoardPreviewLoader boardPreviewLoader;

    public InputField inputField;
    public TMP_Text sureText;
    private Opening opening;
    public void DeleteOpening()
    {
        
        if(inputField.text != opening.name)
        {
            return;
        }

        GameManager.instance.openings.Remove(opening);
        opening.DeleteOpening(opening.name);
        TrainingStats.Current.RemoveOpening(opening.name);

        GameManager.instance.openingTreesData.openingNames.Remove(opening.name);
        if (!string.IsNullOrEmpty(opening.id)) GameManager.instance.openingTreesData.deletedIds.Add(opening.id);
        Destroy(opening.startPos);
        GameManager.instance.openingTreesData.Save();

        GameManager.instance.selcetedOpening = null;
        GameManager.instance.selectedMode = "";

        inputField.text = "";
        boardPreviewLoader.LoadPreviews();
    }
    public void Cancel()
    {
        inputField.text = "";
    }
    public void SetOpeninig(Opening opening)
    {
        this.opening = opening;
        sureText.text = Lang.T("Are you Sure you want to Delete this Opening: {0}", opening.name);
    }
}
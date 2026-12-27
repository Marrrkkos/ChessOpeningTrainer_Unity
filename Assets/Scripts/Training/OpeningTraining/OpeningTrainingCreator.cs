using TMPro;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OpeningTrainingCreator : MonoBehaviour
{
    public OpeningTrainingController openingTrainingController;
    
    public TMP_Text trainingsModeText;
    public InputField inputFieldDepth;
    private int currentDepth = 1;

    public SliderControllerUI depthSliderController;


    // TRAININGS MODE
    
    private int currentIndex = 0;
    private TrainingMode[] modes = {TrainingMode.Learning,TrainingMode.Randomized,TrainingMode.Testing};
    private string[] modeNames = {"Learning", "Randomized", "Testing"};
    public void StartOpeningTraining()
    {
        Opening opening = GameManager.instance.selcetedOpening;

        currentDepth = (int)depthSliderController.slider.value;
        openingTrainingController.InitTraining(opening, currentDepth, modes[currentIndex]);
    }
    
    public void Init()
    {
        Opening opening = GameManager.instance.selcetedOpening;
        currentDepth = Mathf.Max(1, opening.GetMaxDepth(opening.GetStartNode()) - 1);   // Halbzüge nach der Startstellung (GetMaxDepth zählt den Startknoten mit)
        // Beginnt der Gegner, gibt es bei Tiefe 1 nichts zu spielen
        Node start = opening.GetStartNode();
        bool opponentStarts = start.children.Count > 0 && start.children[0].move.movedPiece.color != opening.color;
        int minDepth = opponentStarts && currentDepth > 1 ? 2 : 1;
        depthSliderController.Init(minDepth,currentDepth,minDepth);
        depthSliderController.slider.value = currentDepth;
    }
    public void GoNextMode()
    {
        if(currentIndex == 2)
        {
            currentIndex = 0;
        }
        else
        {  
            currentIndex++;
        }
        trainingsModeText.text = Lang.T(modeNames[currentIndex]);
    }
    public void GoPreviousMode()
    {
        if(currentIndex == 0)
        {
            currentIndex = 2;
        }
        else
        {
            currentIndex--;
        }
        trainingsModeText.text = Lang.T(modeNames[currentIndex]);
    }
}

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Endgames" page of the main menu. Headings and rows are copies of the two templates in the scene.
public class EndgameList : MonoBehaviour
{
    public Transform list;
    public GameObject groupTemplate;
    public GameObject rowTemplate;
    public TMP_Text progress;
    public PieceSet pieceSet;

    private readonly Dictionary<string, GameObject> solvedMarks = new Dictionary<string, GameObject>();

    private readonly List<GameObject> rows = new List<GameObject>();

    private void Awake()
    {
        groupTemplate.SetActive(false);
        rowTemplate.SetActive(false);
        Build();
    }

    private void Build()
    {
        foreach (var group in EndgameExercise.All.GroupBy(e => e.group))
        {
            GameObject heading = Instantiate(groupTemplate, list);
            heading.GetComponentInChildren<TMP_Text>(true).text = Lang.T(group.Key).ToUpper();
            heading.SetActive(true);
            rows.Add(heading);
            foreach (EndgameExercise exercise in group) AddRow(exercise);
        }
    }

    // Also runs when coming back from the board scene
    private void OnEnable()
    {
        Lang.Changed += Rebuild;
        Show();
    }
    private void OnDisable() { Lang.Changed -= Rebuild; }

    private void Rebuild()
    {
        foreach (GameObject row in rows) Destroy(row);
        rows.Clear();
        solvedMarks.Clear();
        Build();
        Show();
    }

    private void Show()
    {
        List<string> solved = TrainingStats.Current.solvedEndgames;
        foreach (var mark in solvedMarks) mark.Value.SetActive(solved.Contains(mark.Key));
        progress.text = Lang.T("{0} of {1} solved", solvedMarks.Keys.Count(solved.Contains), EndgameExercise.All.Count);
    }

    private void AddRow(EndgameExercise exercise)
    {
        Transform row = Instantiate(rowTemplate, list).transform;
        row.name = exercise.id;
        rows.Add(row.gameObject);
        row.Find("Name").GetComponent<TMP_Text>().text = Lang.T(exercise.name);
        row.Find("Goal").GetComponent<TMP_Text>().text = Lang.T(exercise.GoalText);
        row.GetComponent<Button>().onClick.AddListener(() => Open(exercise));
        solvedMarks[exercise.id] = row.Find("Solved").gameObject;
        DrawPosition(row.Find("Board"), exercise.fen);
        row.gameObject.SetActive(true);
    }

    // Small picture of the position, seen from the side the trainee plays
    private void DrawPosition(Transform board, string fen)
    {
        FEN_Handler.FenData data = FEN_Handler.FENToPos(fen);
        for (int i = 0; i < 64; i++)
        {
            if (data.pieceIds[i] == FEN_Handler.EMPTY_SQUARE_ID) continue;
            int square = data.isWhiteTurn ? i : 63 - i;
            Vector2 corner = new Vector2(square % 8, 7 - square / 8) / 8f;

            var image = new GameObject("Piece", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(board, false);
            image.rectTransform.anchorMin = corner;
            image.rectTransform.anchorMax = corner + Vector2.one / 8f;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.sprite = (data.pieceColors[i] == FEN_Handler.WHITE ? pieceSet.whitePieces : pieceSet.blackPieces)[data.pieceIds[i]];
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }

    private static void Open(EndgameExercise exercise)
    {
        GameManager.instance.selectedExercise = exercise;
        GameManager.instance.selectedMode = "Endgame";
        GameManager.instance.sceneSwitcher.Switch();
    }
}

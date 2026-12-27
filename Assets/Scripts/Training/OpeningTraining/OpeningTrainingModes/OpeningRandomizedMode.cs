using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class OpeningRandomizedMode : OpeningTrainerBase
{
    private List<Node> pool = new();

    protected override void Bootstrap()
    {
        lineCounter = 0;
        rightCounter = 0;

        pool = opening.GetAllNodes().Where(n => GetNodeDepth(n) >= 1 && GetNodeDepth(n) <= depth)   // 0 = letzter Zug der Startstellung, wird nicht abgefragt
                                   .ToList();
        Shuffle(pool);
        openingLeafSize = pool.Count;
        onGuiInitCallback?.Invoke(openingLeafSize, 0, opening.name);   // 09.12.: GUI total = positions in the pool (base had sent the leaf count)

        NextRandomNode();
    }

    private void NextRandomNode()
    {
        if (pool.Count == 0)
        {
            EndTrainingCommon();
            return;
        }

        Node n = pool[pool.Count - 1];
        pool.RemoveAt(pool.Count - 1);

        pendingNode = n;
        ReplayAncestors(n);
    }

    public override Move GetNextTrainingBotMove()
    {
        return null;
    }

    // 11.12.: hier gibt es keine Warteschlange – jeder eigene Repertoire-Zug aus dieser Stellung zählt
    protected override bool AlternativeAnnehmen(Move played)
    {
        Node andere = pendingNode.parentNode?.children.Find(c => c.move != null && c.move.Equals(played));
        if (andere == null) return false;
        pendingNode = andere;
        return true;
    }

    protected override void OnPlayerMoveCorrect(Move played)
    {
        lineCounter++;
        rightCounter++;
        onGuiUpdateCallback?.Invoke(true, rightCounter, lineCounter - rightCounter, null);
        NextRandomNode();
    }

    protected override void OnPlayerMoveWrong(Move played)
    {
        lineCounter++;
        onGuiUpdateCallback?.Invoke(false, rightCounter, lineCounter - rightCounter, pendingNode.move);
        NextRandomNode();
    }

    protected override void OnLineComplete()
    {
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}

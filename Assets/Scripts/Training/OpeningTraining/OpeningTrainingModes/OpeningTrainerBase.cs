using System;
using System.Collections.Generic;
using System.Linq;

public abstract class OpeningTrainerBase : IOpeningTrainer
{
    protected Board board;
    protected Opening opening;
    protected int depth;

    protected Node currentNode;
    protected Node pendingNode;
    protected List<Node> queue = new();

    protected int lineCounter;
    protected int rightCounter;
    protected int openingLeafSize;
    protected float timer;

    protected Action<int, int, string> onGuiInitCallback;
    protected Action<bool, int, int, Move> onGuiUpdateCallback;
    protected Action<float, float, float> onTrainingEndCallback;

    public virtual void InitTraining(Opening opening, int depth, Board board, Action<int, int, string> onGuiInitCallback, Action<float, float, float> onTrainingEndCallback)
    {
        this.opening = opening;
        this.depth = Math.Max(1, depth);
        this.board = board;
        this.onGuiInitCallback = onGuiInitCallback;
        this.onTrainingEndCallback = onTrainingEndCallback;

        openingLeafSize = CountLeavesWithinDepth(opening.GetStartNode());
        onGuiInitCallback?.Invoke(openingLeafSize, 0, opening.name);

        Bootstrap();
    }

    public virtual void ResetTraining()
    {
        Bootstrap();
    }

    protected virtual void Bootstrap()
    {
        queue.Clear();
        lineCounter = 0;
        rightCounter = 0;
        timer = 0;

        board.ResetBoard(true);
        foreach (Move m in opening.moves)
        {
            board.DoMove(m, true, false);
        }

        AdvanceToNextPending(opening.GetStartNode());   // 09.12.: Training beginnt nach der Startstellung (vorher: rootNode → Startzüge wurden erneut abgefragt)
        SettleToTraineeTurnOrComplete();
    }

    // Marks `resolvedNode`'s move as committed on the board: its first child becomes
    // the next pending move, its remaining children are queued as separate lines to
    // visit later. Children are only ever queued here, once their parent is actually
    // reached - never eagerly - so a mistake never leaves any of its own descendants
    // sitting in the queue.
    protected void AdvanceToNextPending(Node resolvedNode)
    {
        currentNode = resolvedNode;
        List<Node> children = GetChildrenWithinDepth(currentNode);

        if (children.Count == 0)
        {
            pendingNode = null;
            return;
        }

        pendingNode = children[0];
        for (int i = 1; i < children.Count; i++)
        {
            queue.Add(children[i]);
        }
    }

    // Ply count of `node` counted from the end of the starting position (its own move counts as 1).
    // Used to cut the tree off at the trainee-selected depth. Nodes inside the starting position
    // itself are never trained → int.MaxValue.
    protected int GetNodeDepth(Node node)
    {
        Node start = opening.GetStartNode();
        int count = 0;
        Node cursor = node;
        while (cursor != null && cursor != start)
        {
            if (cursor.move == null) return int.MaxValue;
            count++;
            cursor = cursor.parentNode;
        }
        return cursor == start ? count : int.MaxValue;
    }

    protected List<Node> GetChildrenWithinDepth(Node node)
    {
        if (node.children == null)
        {
            return new List<Node>();
        }
        return node.children.Where(c => GetNodeDepth(c) <= depth).ToList();
    }

    // Same shape as Opening.GetNodeLeafSize, but treats any node whose children all
    // fall past the depth cutoff as a leaf, so progress totals match what the trainer
    // will actually ask the trainee to play.
    protected int CountLeavesWithinDepth(Node node)
    {
        List<Node> children = GetChildrenWithinDepth(node);

        if (children.Count == 0)
        {
            return node.move != null ? 1 : 0;
        }

        int total = 0;
        foreach (Node child in children)
        {
            total += CountLeavesWithinDepth(child);
        }
        return total;
    }

    public virtual Move GetNextTrainingBotMove()
    {
        if (pendingNode == null || pendingNode.move.movedPiece.color == opening.color)
        {
            return null;
        }
        return pendingNode.move;
    }

    protected void AdvanceBotPliesUntilTraineeTurn()
    {
        while (pendingNode != null)
        {
            Move botMove = GetNextTrainingBotMove();
            if (botMove == null)
            {
                return;
            }
            board.DoMove(botMove, true, true);
            AdvanceToNextPending(pendingNode);
        }
    }

    protected void SettleToTraineeTurnOrComplete()
    {
        AdvanceBotPliesUntilTraineeTurn();
        if (pendingNode == null)
        {
            OnLineComplete();
        }
    }

    // Resets the board and replays every ancestor move above `node` - i.e. everything up to
    // (not including) `node` itself. The starting position is part of the tree, so it is only
    // played separately when it is missing there (GetStartNode fell back to rootNode).
    protected void ReplayAncestors(Node node)
    {
        board.ResetBoard(true);
        if (opening.GetStartNode() == opening.rootNode)
        {
            foreach (Move m in opening.moves)
            {
                board.DoMove(m, true, false);
            }
        }

        List<Move> path = new();
        Node cursor = node.parentNode;
        while (cursor != null && cursor.move != null)
        {
            path.Add(cursor.move);
            cursor = cursor.parentNode;
        }
        path.Reverse();
        foreach (Move m in path)
        {
            board.DoMove(m, true, false);
        }
    }

    protected bool JumpToNextQueuedLine()
    {
        if (queue.Count == 0)
        {
            return false;
        }

        Node next = queue[queue.Count - 1];
        queue.RemoveAt(queue.Count - 1);

        ReplayAncestors(next);
        currentNode = next.parentNode;
        pendingNode = next;
        return true;
    }

    protected void AdvanceToNextLineOrEnd()
    {
        if (JumpToNextQueuedLine())
        {
            SettleToTraineeTurnOrComplete();
        }
        else
        {
            EndTrainingCommon();
        }
    }

    // Advances past a just-confirmed-correct pendingNode and continues the line.
    protected void AdvancePastCorrectMove()
    {
        AdvanceToNextPending(pendingNode);
        SettleToTraineeTurnOrComplete();
    }

    public void CheckPlayerMove(Action<bool, int, int, Move> onGuiUpdateCallback)
    {
        this.onGuiUpdateCallback = onGuiUpdateCallback;

        // pendingNode is only null once the current line is already resolved (depth
        // cutoff or real leaf) - a move reaching us here isn't a wrong answer, there's
        // simply nothing left to grade it against, so it's ignored rather than punished.
        if (pendingNode == null)
        {
            return;
        }

        Move played = board.currentGame.playedMoves.Last();
        bool correct = pendingNode.move.Equals(played) || AlternativeAnnehmen(played);

        if (correct)
        {
            OnPlayerMoveCorrect(played);
        }
        else
        {
            OnPlayerMoveWrong(played);
        }
    }

    // 11.12.: Verzweigung im eigenen Repertoire – ein anderer eigener Zug, der hier noch offen ist,
    // zählt auch: er wird mit dem erwarteten Zug getauscht, der erwartete kommt später dran.
    protected virtual bool AlternativeAnnehmen(Move played)
    {
        int i = queue.FindIndex(q => q.parentNode == pendingNode.parentNode && q.move.Equals(played));
        if (i < 0) return false;
        (queue[i], pendingNode) = (pendingNode, queue[i]);
        return true;
    }

    // Anzahl noch offener eigener Repertoire-Züge in der aktuellen Stellung (> 1 = hier verzweigen mehrere Linien)
    public int EigeneZuegeHier
    {
        get
        {
            if (pendingNode?.parentNode == null || pendingNode.move.movedPiece.color != opening.color) return 0;
            return 1 + queue.Count(q => q.parentNode == pendingNode.parentNode);
        }
    }

    protected abstract void OnPlayerMoveCorrect(Move played);
    protected abstract void OnPlayerMoveWrong(Move played);
    protected abstract void OnLineComplete();

    protected void EndTrainingCommon()
    {
        board.ResetBoard(true);
        foreach (Move m in opening.moves)
        {
            board.DoMove(m, true, false);
        }
        board.gameController.openingTrainingActive = false;
        onTrainingEndCallback?.Invoke(openingLeafSize, rightCounter, timer);
    }
}

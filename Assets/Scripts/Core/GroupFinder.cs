using System.Collections.Generic;

public sealed class GroupFinder
{
    private readonly BoardModel _model;
    private readonly bool[] _visited;
    private readonly Queue<int> _queue = new Queue<int>(256);

    public GroupFinder(BoardModel model)
    {
        _model = model;
        _visited = new bool[model.Config.Size];
    }

    public void ResetVisited()
    {
        System.Array.Clear(_visited, 0, _visited.Length);
    }

    public void FindGroup(int startIndex, List<int> outGroup)
    {
        outGroup.Clear();

        int startColor = _model.Cells[startIndex];
        if (startColor == BoardModel.EMPTY)
            return;

        ResetVisited();

        _visited[startIndex] = true;
        _queue.Clear();
        _queue.Enqueue(startIndex);

        while (_queue.Count > 0)
        {
            int idx = _queue.Dequeue();
            outGroup.Add(idx);

            int r = _model.Row(idx);
            int c = _model.Col(idx);

            TryEnqueue(r + 1, c, startColor);
            TryEnqueue(r - 1, c, startColor);
            TryEnqueue(r, c + 1, startColor);
            TryEnqueue(r, c - 1, startColor);
        }
    }

    private void TryEnqueue(int r, int c, int color)
    {
        if (!_model.InBounds(r, c)) return;
        int idx = _model.Index(r, c);
        if (_visited[idx]) return;
        if (_model.Cells[idx] != color) return;

        _visited[idx] = true;
        _queue.Enqueue(idx);
    }
}
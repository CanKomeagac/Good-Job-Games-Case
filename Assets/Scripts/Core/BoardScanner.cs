using System.Collections.Generic;

public sealed class BoardScanner
{
    private readonly BoardModel _model;
    private readonly bool[] _visited;
    private readonly Queue<int> _queue = new Queue<int>(256);

    public BoardScanner(BoardModel model)
    {
        _model = model;
        _visited = new bool[model.Config.Size];
    }

    public void ComputeIconLevels(IconLevel[] outIconLevels)
    {
        System.Array.Clear(outIconLevels, 0, outIconLevels.Length);
        System.Array.Clear(_visited, 0, _visited.Length);

        int size = _model.Config.Size;
        var group = new List<int>(64);

        for (int i = 0; i < size; i++)
        {
            if (_visited[i]) continue;
            int color = _model.Cells[i];
            if (color == BoardModel.EMPTY) { _visited[i] = true; continue; }

            Flood(i, color, group);

            var level = IconLevelCalculator.LevelForSize(group.Count, _model.Config);
            for (int g = 0; g < group.Count; g++)
                outIconLevels[group[g]] = level;

            group.Clear();
        }
    }

    private void Flood(int start, int color, List<int> outGroup)
    {
        outGroup.Clear();
        _queue.Clear();

        _visited[start] = true;
        _queue.Enqueue(start);

        while (_queue.Count > 0)
        {
            int idx = _queue.Dequeue();
            outGroup.Add(idx);

            int r = _model.Row(idx);
            int c = _model.Col(idx);

            Try(r + 1, c, color);
            Try(r - 1, c, color);
            Try(r, c + 1, color);
            Try(r, c - 1, color);
        }
    }

    private void Try(int r, int c, int color)
    {
        if (!_model.InBounds(r, c)) return;
        int idx = _model.Index(r, c);
        if (_visited[idx]) return;
        if (_model.Cells[idx] != color) return;

        _visited[idx] = true;
        _queue.Enqueue(idx);
    }
}
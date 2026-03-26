using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardModel
{

    public const int EMPTY   = -1;
    public const int BOMB    = -2;
    public const int BALLOON = -3;


    public readonly BoardConfig Config;
    public readonly int[] Cells;

    private readonly System.Random _rng;


    public BoardModel(BoardConfig config, int seed)
    {
        Config = config;
        Cells = new int[config.Size];
        _rng = new System.Random(seed);

        for (int i = 0; i < Cells.Length; i++)
            Cells[i] = EMPTY;
    }


    public int Index(int r, int c) => r * Config.cols + c;
    public int Row(int idx) => idx / Config.cols;
    public int Col(int idx) => idx % Config.cols;

    public bool InBounds(int r, int c)
    {
        return r >= 0 && r < Config.rows && c >= 0 && c < Config.cols;
    }

    public void FillRandom()
    {
        for (int i = 0; i < Cells.Length; i++)
            Cells[i] = _rng.Next(0, Config.colors);
    }


    public int CountBalloons()
    {
        int count = 0;
        for (int i = 0; i < Cells.Length; i++)
            if (Cells[i] == BALLOON)
                count++;
        return count;
    }


    public void GetGroup(int startIdx, List<int> outGroup)
    {
        outGroup.Clear();

        int color = Cells[startIdx];

        if (color < 0)
            return;

        bool[] visited = new bool[Cells.Length];
        Queue<int> q = new Queue<int>();

        visited[startIdx] = true;
        q.Enqueue(startIdx);

        while (q.Count > 0)
        {
            int idx = q.Dequeue();
            outGroup.Add(idx);

            int r = Row(idx);
            int c = Col(idx);

            TryVisit(r + 1, c, color, visited, q);
            TryVisit(r - 1, c, color, visited, q);
            TryVisit(r, c + 1, color, visited, q);
            TryVisit(r, c - 1, color, visited, q);
        }
    }

    private void TryVisit(int r, int c, int color, bool[] visited, Queue<int> q)
    {
        if (!InBounds(r, c)) return;

        int idx = Index(r, c);
        if (visited[idx]) return;


        if (Cells[idx] != color)
            return;

        visited[idx] = true;
        q.Enqueue(idx);
    }

    public void RemoveGroup(IReadOnlyList<int> group)
    {
        for (int i = 0; i < group.Count; i++)
            Cells[group[i]] = EMPTY;
    }


    public int RemoveBalloonsAdjacentToGroup(
        IReadOnlyList<int> group,
        List<int> removedBalloonIndices
    )
    {
        removedBalloonIndices.Clear();
        bool[] marked = new bool[Cells.Length];

        for (int i = 0; i < group.Count; i++)
        {
            int idx = group[i];
            int r = Row(idx);
            int c = Col(idx);

            CheckBalloon(r + 1, c, marked, removedBalloonIndices);
            CheckBalloon(r - 1, c, marked, removedBalloonIndices);
            CheckBalloon(r, c + 1, marked, removedBalloonIndices);
            CheckBalloon(r, c - 1, marked, removedBalloonIndices);
        }

        for (int i = 0; i < removedBalloonIndices.Count; i++)
            Cells[removedBalloonIndices[i]] = EMPTY;

        return removedBalloonIndices.Count;
    }

    private void CheckBalloon(
        int r,
        int c,
        bool[] marked,
        List<int> list
    )
    {
        if (!InBounds(r, c)) return;

        int idx = Index(r, c);
        if (marked[idx]) return;

        if (Cells[idx] == BALLOON)
        {
            marked[idx] = true;
            list.Add(idx);
        }
    }


    public void ApplyGravityAndRefill()
    {
        for (int c = 0; c < Config.cols; c++)
        {
            int writeRow = 0;

            for (int r = 0; r < Config.rows; r++)
            {
                int idx = Index(r, c);
                int v = Cells[idx];

                if (v == EMPTY) continue;

                int writeIdx = Index(writeRow, c);
                if (writeIdx != idx)
                {
                    Cells[writeIdx] = v;
                    Cells[idx] = EMPTY;
                }

                writeRow++;
            }


            for (int r = writeRow; r < Config.rows; r++)
            {
                int idx = Index(r, c);
                Cells[idx] = _rng.Next(0, Config.colors);
            }
        }
    }


    public bool HasAnyMove_Min2()
    {
        List<int> tmp = new List<int>(8);

        for (int i = 0; i < Cells.Length; i++)
        {
            if (Cells[i] < 0) continue;

            GetGroup(i, tmp);
            if (tmp.Count >= 2)
                return true;
        }

        return false;
    }


    public void ShuffleDeterministicOnce()
    {
        List<int> colors = new List<int>(Cells.Length);

        for (int i = 0; i < Cells.Length; i++)
            if (Cells[i] >= 0)
                colors.Add(Cells[i]);


        for (int i = colors.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (colors[i], colors[j]) = (colors[j], colors[i]);
        }

        int read = 0;
        for (int i = 0; i < Cells.Length; i++)
        {
            if (Cells[i] >= 0)
                Cells[i] = colors[read++];
        }
    }
}

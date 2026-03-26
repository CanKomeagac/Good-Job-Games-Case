using UnityEngine;

[System.Serializable]
public struct BoardConfig
{
    [Range(2, 10)] public int rows;
    [Range(2, 10)] public int cols;
    [Range(1, 6)] public int colors;
    public int A;
    public int B;
    public int C;

    public int Size => rows * cols;

    public BoardConfig(int rows, int cols, int colors, int a, int b, int c)
    {
        this.rows = rows;
        this.cols = cols;
        this.colors = colors;
        A = a; B = b; C = c;
    }
}

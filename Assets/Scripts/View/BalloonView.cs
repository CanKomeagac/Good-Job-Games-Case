using UnityEngine;

public sealed class BalloonView : MonoBehaviour
{
    public int Index { get; private set; } = -1;

    public void SetIndex(int idx) => Index = idx;
}
using UnityEngine;

[CreateAssetMenu(menuName = "GJGCase/Level Database")]
public sealed class LevelDatabase : ScriptableObject
{
    public LevelData[] levels;
    public int Count => levels != null ? levels.Length : 0;

    public LevelData Get(int index)
    {
        if (levels == null || levels.Length == 0) return null;
        index = Mathf.Clamp(index, 0, levels.Length - 1);
        return levels[index];
    }
}
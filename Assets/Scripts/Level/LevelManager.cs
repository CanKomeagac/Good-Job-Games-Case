using UnityEngine;

public sealed class LevelManager : MonoBehaviour
{
    public static LevelManager I { get; private set; }

    [SerializeField] private LevelDatabase database;

    public int SelectedIndex { get; private set; }

    private const string P_LEVEL = "selected_level";

    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);

        SelectedIndex = PlayerPrefs.GetInt(P_LEVEL, 0);
    }

    public void SetDatabase(LevelDatabase db)
    {
        database = db;
    }

    public LevelData GetSelectedLevel()
    {
        if (database == null) return null;
        return database.Get(SelectedIndex);
    }

    public void SelectLevel(int index)
    {
        SelectedIndex = index;
        PlayerPrefs.SetInt(P_LEVEL, index);
        PlayerPrefs.Save();
    }
}
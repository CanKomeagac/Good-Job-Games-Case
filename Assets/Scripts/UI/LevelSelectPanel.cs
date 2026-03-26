using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LevelSelectPanel : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Game";


    public void PlayLevel(int levelIndex)
    {
        PlayerPrefs.SetInt("selected_level", levelIndex);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName);
    }
    
    public void Back(GameObject levelSelectPanel)
    {
        levelSelectPanel.SetActive(false);
    }
}
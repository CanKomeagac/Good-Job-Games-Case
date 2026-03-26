using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class OptionsMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject panelRoot;  
    [SerializeField] private CanvasGroup canvasGroup;  

    [Header("Buttons")]
    [SerializeField] private Button openButton; 
    [SerializeField] private Button resumeButton; 
    [SerializeField] private Button quitButton;  

    [Header("Toggles")]
    [SerializeField] private Toggle sfxToggle;
    [SerializeField] private Toggle musicToggle;

    [Header("Sprites")]
    [SerializeField] private Image sfxIcon;        
    [SerializeField] private Sprite sfxOnSprite;
    [SerializeField] private Sprite sfxOffSprite;

    [SerializeField] private Image musicIcon;      
    [SerializeField] private Sprite musicOnSprite;
    [SerializeField] private Sprite musicOffSprite;

    [Header("Scene")]
    [SerializeField] private string menuSceneName = "Menu";

    // PlayerPrefs keys
    private const string P_SFX_ON = "opt_sfx_on";
    private const string P_MUSIC_ON = "opt_music_on";

    private bool _isOpen;

    private void Awake()
    {
        if (canvasGroup == null && panelRoot != null)
            canvasGroup = panelRoot.GetComponent<CanvasGroup>();

        if (openButton != null) openButton.onClick.AddListener(Open);
        if (resumeButton != null) resumeButton.onClick.AddListener(Close);
        if (quitButton != null) quitButton.onClick.AddListener(QuitToMenu);

        if (sfxToggle != null) sfxToggle.onValueChanged.AddListener(OnSfxToggleChanged);
        if (musicToggle != null) musicToggle.onValueChanged.AddListener(OnMusicToggleChanged);
    }

    private void Start()
    {
        bool sfxOn = PlayerPrefs.GetInt(P_SFX_ON, 1) == 1;
        bool musicOn = PlayerPrefs.GetInt(P_MUSIC_ON, 1) == 1;

        if (sfxToggle != null)
        {
            sfxToggle.onValueChanged.RemoveListener(OnSfxToggleChanged);
            sfxToggle.isOn = sfxOn;
            sfxToggle.onValueChanged.AddListener(OnSfxToggleChanged);
        }

        if (musicToggle != null)
        {
            musicToggle.onValueChanged.RemoveListener(OnMusicToggleChanged);
            musicToggle.isOn = musicOn;
            musicToggle.onValueChanged.AddListener(OnMusicToggleChanged);
        }

        ApplySfxIcon(sfxOn);
        ApplyMusicIcon(musicOn);


        if (MusicManager.Instance != null)
            MusicManager.Instance.ApplyFromPrefs();

        SetPanelActive(false);
    }

    private void Update()
    {
        if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }


    public void Open()
    {
        if (_isOpen) return;
        _isOpen = true;

        SetPanelActive(true);
        Time.timeScale = 0f;
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;

        SetPanelActive(false);
        Time.timeScale = 1f;
    }

    private void SetPanelActive(bool active)
    {
        if (panelRoot != null) panelRoot.SetActive(active);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = active ? 1f : 0f;
            canvasGroup.interactable = active;
            canvasGroup.blocksRaycasts = active;
        }
    }

    private void OnSfxToggleChanged(bool on)
    {
        PlayerPrefs.SetInt(P_SFX_ON, on ? 1 : 0);
        PlayerPrefs.Save();

        ApplySfxIcon(on);

    }

    private void OnMusicToggleChanged(bool on)
    {
        PlayerPrefs.SetInt(P_MUSIC_ON, on ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMusicIcon(on);


        if (MusicManager.Instance != null)
            MusicManager.Instance.SetMusicOn(on);
    }

    private void ApplySfxIcon(bool on)
    {
        if (sfxIcon == null) return;
        if (on && sfxOnSprite != null) sfxIcon.sprite = sfxOnSprite;
        if (!on && sfxOffSprite != null) sfxIcon.sprite = sfxOffSprite;
    }

    private void ApplyMusicIcon(bool on)
    {
        if (musicIcon == null) return;
        if (on && musicOnSprite != null) musicIcon.sprite = musicOnSprite;
        if (!on && musicOffSprite != null) musicIcon.sprite = musicOffSprite;
    }


    private void QuitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }


    public static bool IsSfxOn() => PlayerPrefs.GetInt(P_SFX_ON, 1) == 1;
    public static bool IsMusicOn() => PlayerPrefs.GetInt(P_MUSIC_ON, 1) == 1;
}

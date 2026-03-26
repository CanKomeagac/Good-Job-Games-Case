using UnityEngine;
using UnityEngine.UI;

public sealed class MenuSettingsUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Toggle sfxToggle;
    [SerializeField] private Toggle musicToggle;

    [Header("Icons")]
    [SerializeField] private Image sfxIcon;
    [SerializeField] private Sprite sfxOnSprite;
    [SerializeField] private Sprite sfxOffSprite;

    [SerializeField] private Image musicIcon;
    [SerializeField] private Sprite musicOnSprite;
    [SerializeField] private Sprite musicOffSprite;

    private const string P_SFX_ON = "opt_sfx_on";
    private const string P_MUSIC_ON = "opt_music_on";

    private void Awake()
    {
        if (sfxToggle != null) sfxToggle.onValueChanged.AddListener(OnSfxChanged);
        if (musicToggle != null) musicToggle.onValueChanged.AddListener(OnMusicChanged);
    }

    private void Start()
    {
        bool sfxOn = PlayerPrefs.GetInt(P_SFX_ON, 1) == 1;
        bool musicOn = PlayerPrefs.GetInt(P_MUSIC_ON, 1) == 1;

        if (sfxToggle != null)
        {
            sfxToggle.onValueChanged.RemoveListener(OnSfxChanged);
            sfxToggle.isOn = sfxOn;
            sfxToggle.onValueChanged.AddListener(OnSfxChanged);
        }

        if (musicToggle != null)
        {
            musicToggle.onValueChanged.RemoveListener(OnMusicChanged);
            musicToggle.isOn = musicOn;
            musicToggle.onValueChanged.AddListener(OnMusicChanged);
        }

        ApplySfxIcon(sfxOn);
        ApplyMusicIcon(musicOn);
        if (MusicManager.Instance != null)
            MusicManager.Instance.ApplyFromPrefs();

    }

    private void OnSfxChanged(bool on)
    {
        PlayerPrefs.SetInt(P_SFX_ON, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplySfxIcon(on);
    }

    private void OnMusicChanged(bool on)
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
}

using UnityEngine;

public sealed class MusicManager : MonoBehaviour
{
    private const string P_MUSIC_ON = "opt_music_on";

    public static MusicManager Instance { get; private set; }

    [SerializeField] private AudioSource musicSource;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        ApplyFromPrefs();
    }

    public void ApplyFromPrefs()
    {
        bool musicOn = PlayerPrefs.GetInt(P_MUSIC_ON, 1) == 1;

        if (musicSource == null) return;

        if (musicOn)
        {
            if (!musicSource.isPlaying) musicSource.Play();
            musicSource.mute = false;
        }
        else
        {
            musicSource.mute = true;
        }
    }

    public void SetMusicOn(bool on)
    {
        PlayerPrefs.SetInt(P_MUSIC_ON, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyFromPrefs();
    }
}
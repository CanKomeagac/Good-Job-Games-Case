using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class UIButtonSfxManager : MonoBehaviour
{
    public static UIButtonSfxManager Instance { get; private set; }


    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.35f;


    [SerializeField] private bool randomPitch = true;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);


    private readonly HashSet<int> _wiredButtonInstanceIds = new HashSet<int>(512);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (source == null)
        {
            source = GetComponentInChildren<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        WireAllButtonsInScene();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        WireAllButtonsInScene();
    }

    private void WireAllButtonsInScene()
    {
        var buttons = FindObjectsOfType<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            if (b == null) continue;

            int id = b.GetInstanceID();
            if (_wiredButtonInstanceIds.Contains(id))
                continue;

            _wiredButtonInstanceIds.Add(id);
            
            b.onClick.AddListener(PlayClick);
        }
    }

    public void PlayClick()
    {
        if (source == null || clickClip == null) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        if (randomPitch)
            source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        else
            source.pitch = 1f;

        source.PlayOneShot(clickClip, clickVolume);
    }
}

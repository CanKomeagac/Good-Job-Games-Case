using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private CanvasGroup mainPanel;
    [SerializeField] private CanvasGroup settingsPanel;
    [SerializeField] private GameObject LevelSelectPanelUI;
    [SerializeField] private float fadeDuration = 0.12f;
    

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Game";


    private CanvasGroup _current;
    private float _t;
    private bool _fading;
    private CanvasGroup _from, _to;

    private void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(OnPlay);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => Show(settingsPanel));
    }

    private void Start()
    {

        SetGroup(mainPanel, true, instant:true);
        SetGroup(settingsPanel, false, instant:true);
        _current = mainPanel;
    }

    private void Update()
    {
        if (!_fading) return;

        _t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, fadeDuration);
        float a = Mathf.Clamp01(_t);

        _from.alpha = 1f - a;
        _to.alpha = a;

        if (a >= 1f)
        {
            _fading = false;
            SetGroup(_from, false, instant:true);
            SetGroup(_to, true, instant:true);
            _current = _to;
        }
    }

    public void Show(CanvasGroup target)
    {
        if (target == null || target == _current) return;


        SetGroup(target, true, instant:true);
        target.alpha = 0f;

        _from = _current;
        _to = target;
        _t = 0f;
        _fading = true;


        _from.interactable = false;
        _from.blocksRaycasts = false;
        _to.interactable = false;
        _to.blocksRaycasts = false;
    }

    private void SetGroup(CanvasGroup g, bool on, bool instant)
    {
        if (g == null) return;
        g.gameObject.SetActive(on);
        g.alpha = on ? 1f : 0f;
        g.interactable = on;
        g.blocksRaycasts = on;
    }

    private void OnPlay()
    {
        LevelSelectPanelUI.SetActive(true);
    }
    
}

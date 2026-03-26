using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class DeadlockUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Button shuffleButton;

    [Header("Fade")]
    [SerializeField] private float fadeIn = 0.20f;
    [SerializeField] private float fadeOut = 0.15f;

    public event Action ShuffleClicked;

    private Coroutine _co;

    private void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        shuffleButton.onClick.AddListener(() => ShuffleClicked?.Invoke());

        SetVisible(false, instant: true);
    }

    public void SetVisible(bool visible, bool instant = false)
    {
        if (_co != null) StopCoroutine(_co);

        if (instant)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            return;
        }

        _co = StartCoroutine(FadeRoutine(visible));
    }

    private IEnumerator FadeRoutine(bool visible)
    {
        float start = group.alpha;
        float end = visible ? 1f : 0f;
        float dur = visible ? fadeIn : fadeOut;

        if (visible)
        {
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);
            group.alpha = Mathf.Lerp(start, end, a);
            yield return null;
        }

        group.alpha = end;

        if (!visible)
        {
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        _co = null;
    }
}
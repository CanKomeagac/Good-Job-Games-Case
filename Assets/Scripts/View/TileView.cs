using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class TileView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sr;

    public int CurrentIndex { get; private set; } = -1;

    private void Reset()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void SetIndex(int index) => CurrentIndex = index;

    public void SetSprite(Sprite sprite)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
    }

    public void SetWorldPos(Vector3 pos)
    {
        transform.position = pos;
    }

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
    }

    public void SetHighlight(bool on)
    {
        transform.localScale = on ? Vector3.one * 1.02f : Vector3.one;
    }
    public void SetSortingOrder(int order)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = order;
    }

    public Coroutine Run(IEnumerator routine) => StartCoroutine(routine);

    public void StopAllTileCoroutines()
    {
        StopAllCoroutines();
        transform.localScale = Vector3.one;
        transform.localPosition = Vector3.zero;
    }
}
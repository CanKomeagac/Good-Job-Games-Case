using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardView : MonoBehaviour
{
    [Header("Prefabs,Sprites")]
    [SerializeField] private TileView tilePrefab;
    [SerializeField] private SpriteLibrary spriteLibrary;
    [SerializeField] private Sprite bombSprite;
    
    [Header("Bomb")]
    [SerializeField] private float bombScale = 0.72f;

    [Header("Extra SFX")]
    [SerializeField] private AudioClip balloonPopClip;
    [SerializeField] private AudioClip bombExplodeClip;

    [SerializeField, Range(0f, 1f)] private float balloonPopVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float bombExplodeVolume = 0.45f;

    [Header("SFX")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip invalidClip;

    [SerializeField] private float invalidCooldown = 0.08f;
    [SerializeField] private float landCooldown = 0.05f;

    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float invalidVolume = 0.25f;
    [SerializeField, Range(0f, 1f)] private float landVolume = 0.25f;

    private float _nextInvalidTime;
    private float _nextLandTime;

    [Header("Layout")]
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private Vector2 origin = new Vector2(-4f, -4f);
    [SerializeField] private float tileScale = 0.86f;

    [Header("Animation")]
    [SerializeField] private float dropDuration = 0.14f;
    [SerializeField] private int spawnExtraRows = 4;

    [Header("Balloons")]
    [SerializeField] private SpriteRenderer balloonPrefab;
    [SerializeField] private string obstacleSortingLayer = "Obstacles";
    [SerializeField] private int obstacleSortingOrder = 6000;
    [SerializeField] private float balloonScale = 0.86f;

    [Header("Pop VFX")]
    [SerializeField] private ParticleSystem popVfxPrefab;
    [SerializeField] private string vfxSortingLayerName = "VFX";
    [SerializeField] private int vfxSortingOrder = 5000;
    
    [SerializeField] private Sprite dropsBaseSprite;
    [SerializeField] private Color[] tileColorsById;
    private Sprite[] _dropsSpritesByColor;

    [Header("Balloon Pop VFX")]
    [SerializeField] private ParticleSystem balloonPopVfxPrefab;
    [SerializeField] private int balloonVfxSortingOrder = 6500;

    private TileView[] _map;
    private SpriteRenderer[] _balloonMap;

    private readonly Stack<TileView> _tilePool = new Stack<TileView>(256);
    private readonly Stack<SpriteRenderer> _balloonPool = new Stack<SpriteRenderer>(64);
    private readonly Queue<ParticleSystem> _vfxPool = new Queue<ParticleSystem>(32);

    private void Awake()
    {
        if (sfxSource == null)
            sfxSource = GetComponentInChildren<AudioSource>();

        BuildDropsSpritesIfNeeded();
    }

    public void Build(BoardModel model)
    {
        _map = new TileView[model.Config.Size];
        _balloonMap = new SpriteRenderer[model.Config.Size];
    }

    public void CreateFromModel(BoardModel model, IconLevel[] iconLevels)
    {
        if (_map == null || _map.Length != model.Config.Size)
            _map = new TileView[model.Config.Size];

        if (_balloonMap == null || _balloonMap.Length != model.Config.Size)
            _balloonMap = new SpriteRenderer[model.Config.Size];

        for (int i = 0; i < _map.Length; i++)
        {
            if (_map[i] != null)
            {
                ReturnTile(_map[i]);
                _map[i] = null;
            }
        }

        for (int i = 0; i < _balloonMap.Length; i++)
        {
            if (_balloonMap[i] != null)
            {
                ReturnBalloon(_balloonMap[i]);
                _balloonMap[i] = null;
            }
        }

        for (int i = 0; i < model.Config.Size; i++)
        {
            int v = model.Cells[i];
            if (v == BoardModel.EMPTY) continue;

            int r = model.Row(i);
            int c = model.Col(i);
            Vector3 pos = CellToWorld(r, c);

            if (v == BoardModel.BALLOON)
            {
                var b = GetBalloon();
                b.transform.position = pos;
                b.sortingLayerName = obstacleSortingLayer;
                b.sortingOrder = obstacleSortingOrder;
                b.gameObject.SetActive(true);
                _balloonMap[i] = b;
                continue;
            }

            var tv = GetTile();
            tv.SetActive(true);
            tv.SetIndex(i);
            tv.SetWorldPos(pos);
            tv.transform.localScale = Vector3.one * tileScale;
            tv.SetSortingOrder(GetSortOrderForRow(r));

            if (v == BoardModel.BOMB)
            {
                tv.SetSprite(bombSprite);
                tv.transform.localScale = Vector3.one * bombScale;
            }
            else
            {
                tv.SetSprite(spriteLibrary.Get(v, iconLevels[i]));
                tv.transform.localScale = Vector3.one * tileScale;
            }

            _map[i] = tv;
        }
    }

    public IEnumerator AnimateToModel(BoardModel oldModel, BoardModel newModel, IconLevel[] iconLevels)
    {
        int rows = newModel.Config.rows;
        int cols = newModel.Config.cols;
        int size = newModel.Config.Size;

        TileView[] newTiles = new TileView[size];
        SpriteRenderer[] newBalloons = new SpriteRenderer[size];

        Vector3[] startT = new Vector3[size];
        Vector3[] targetT = new Vector3[size];

        Vector3[] startB = new Vector3[size];
        Vector3[] targetB = new Vector3[size];

        float maxDist = 0f;

        for (int c = 0; c < cols; c++)
        {
            List<TileView> colTiles = new List<TileView>(rows);
            List<SpriteRenderer> colBalloons = new List<SpriteRenderer>(rows);

            for (int r = 0; r < rows; r++)
            {
                int oldIdx = oldModel.Index(r, c);
                int ov = oldModel.Cells[oldIdx];

                if (ov == BoardModel.EMPTY) continue;

                if (ov == BoardModel.BALLOON)
                {
                    var b = (_balloonMap != null) ? _balloonMap[oldIdx] : null;
                    if (b != null) colBalloons.Add(b);
                }
                else
                {
                    var tv = (_map != null) ? _map[oldIdx] : null;
                    if (tv != null) colTiles.Add(tv);
                }
            }

            int readTile = 0;
            int readBalloon = 0;

            for (int r = 0; r < rows; r++)
            {
                int newIdx = newModel.Index(r, c);
                int nv = newModel.Cells[newIdx];

                if (nv == BoardModel.EMPTY) continue;

                Vector3 targetPos = CellToWorld(r, c);

                if (nv == BoardModel.BALLOON)
                {
                    SpriteRenderer b;

                    if (readBalloon < colBalloons.Count)
                    {
                        b = colBalloons[readBalloon++];
                    }
                    else
                    {
                        b = GetBalloon();
                        b.gameObject.SetActive(true);
                        b.transform.position = CellToWorld(rows + spawnExtraRows, c);
                    }

                    newBalloons[newIdx] = b;
                    startB[newIdx] = b.transform.position;
                    targetB[newIdx] = targetPos;

                    float dist = Mathf.Abs(startB[newIdx].y - targetPos.y);
                    if (dist > maxDist) maxDist = dist;

                    b.sortingLayerName = obstacleSortingLayer;
                    b.sortingOrder = obstacleSortingOrder;
                }
                else
                {
                    TileView tv;

                    if (readTile < colTiles.Count)
                    {
                        tv = colTiles[readTile++];
                    }
                    else
                    {
                        tv = GetTile();
                        tv.SetActive(true);
                        tv.transform.localScale = Vector3.one * tileScale;
                        tv.SetWorldPos(CellToWorld(rows + spawnExtraRows, c));
                    }

                    newTiles[newIdx] = tv;
                    startT[newIdx] = tv.transform.position;
                    targetT[newIdx] = targetPos;

                    float dist = Mathf.Abs(startT[newIdx].y - targetPos.y);
                    if (dist > maxDist) maxDist = dist;

                    tv.SetIndex(newIdx);
                    tv.SetSortingOrder(GetSortOrderForRow(r));

                    if (nv == BoardModel.BOMB)
                    {
                        tv.SetSprite(bombSprite);
                        tv.transform.localScale = Vector3.one * bombScale;
                    }
                    else
                    {
                        tv.SetSprite(spriteLibrary.Get(nv, iconLevels[newIdx]));
                        tv.transform.localScale = Vector3.one * tileScale;
                    }
                }
            }
        }

        float fallDuration = Mathf.Clamp(dropDuration + maxDist * 0.06f, 0.14f, 0.45f);

        float t = 0f;
        while (t < fallDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / fallDuration);

            float e = EaseInQuad(u);

            for (int i = 0; i < size; i++)
            {
                if (newTiles[i] != null)
                    newTiles[i].SetWorldPos(Vector3.Lerp(startT[i], targetT[i], e));

                if (newBalloons[i] != null)
                    newBalloons[i].transform.position = Vector3.Lerp(startB[i], targetB[i], e);
            }

            yield return null;
        }

        for (int i = 0; i < size; i++)
        {
            if (newTiles[i] != null) newTiles[i].SetWorldPos(targetT[i]);
            if (newBalloons[i] != null) newBalloons[i].transform.position = targetB[i];
        }

        PlayLandSfx();

        CleanupUnused(_map, newTiles);
        CleanupUnused(_balloonMap, newBalloons);

        _map = newTiles;
        _balloonMap = newBalloons;
    }

    private void CleanupUnused(TileView[] oldArr, TileView[] newArr)
    {
        if (oldArr == null) return;

        HashSet<TileView> used = new HashSet<TileView>();
        for (int i = 0; i < newArr.Length; i++)
            if (newArr[i] != null) used.Add(newArr[i]);

        for (int i = 0; i < oldArr.Length; i++)
        {
            var tv = oldArr[i];
            if (tv != null && !used.Contains(tv))
                ReturnTile(tv);
        }
    }

    private void CleanupUnused(SpriteRenderer[] oldArr, SpriteRenderer[] newArr)
    {
        if (oldArr == null) return;

        HashSet<SpriteRenderer> used = new HashSet<SpriteRenderer>();
        for (int i = 0; i < newArr.Length; i++)
            if (newArr[i] != null) used.Add(newArr[i]);

        for (int i = 0; i < oldArr.Length; i++)
        {
            var b = oldArr[i];
            if (b != null && !used.Contains(b))
                ReturnBalloon(b);
        }
    }

    public void RemoveInstant(IReadOnlyList<int> indices)
    {
        if (_map == null || indices == null) return;

        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            if (idx < 0 || idx >= _map.Length) continue;

            var tv = _map[idx];
            if (tv == null) continue;

            ReturnTile(tv);
            _map[idx] = null;
        }
    }

    public void RemoveBalloonsInstant(IReadOnlyList<int> indices)
    {
        if (_balloonMap == null || indices == null) return;

        PlayBalloonPopSfx();

        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            if (idx < 0 || idx >= _balloonMap.Length) continue;

            var b = _balloonMap[idx];
            if (b == null) continue;

            PlayBalloonPopVfxAt(b.transform.position);

            ReturnBalloon(b);
            _balloonMap[idx] = null;
        }
    }

    public void ShakeTile(int idx, float duration = 0.1f, float strength = 0.06f, int shakes = 10)
    {
        if (_map == null) return;
        if (idx < 0 || idx >= _map.Length) return;

        var tv = _map[idx];
        if (tv == null) return;

        StartCoroutine(ShakeRoutine(tv, duration, strength, shakes));
    }

    private IEnumerator ShakeRoutine(TileView tv, float duration, float strength, int shakes)
    {
        Vector3 basePos = tv.transform.localPosition;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float a = t / duration;
            float x = Mathf.Sin(a * shakes * Mathf.PI * 2f) * strength * (1f - a);
            tv.transform.localPosition = basePos + new Vector3(x, 0f, 0f);
            yield return null;
        }

        tv.transform.localPosition = basePos;
    }

    public IEnumerator PulseGroup(IReadOnlyList<int> indices, float duration = 0.12f, float scaleUp = 1.15f)
    {
        if (_map == null || indices == null) yield break;

        var tiles = new List<TileView>(indices.Count);
        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            if (idx < 0 || idx >= _map.Length) continue;
            var tv = _map[idx];
            if (tv != null) tiles.Add(tv);
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duration);
            float s = Mathf.Lerp(1f, scaleUp, Mathf.Sin(u * Mathf.PI));

            for (int i = 0; i < tiles.Count; i++)
                tiles[i].transform.localScale = Vector3.one * (tileScale * s);

            yield return null;
        }

        for (int i = 0; i < tiles.Count; i++)
            tiles[i].transform.localScale = Vector3.one * tileScale;
    }

    public void PopGroupVfx(IReadOnlyList<int> indices, int colorId)
    {
        if (indices == null || indices.Count == 0) return;
        if (popVfxPrefab == null) return;

        BuildDropsSpritesIfNeeded();

        for (int i = 0; i < indices.Count; i++)
        {
            int idx = indices[i];
            if (_map == null || idx < 0 || idx >= _map.Length) continue;

            var tv = _map[idx];
            if (tv == null) continue;

            PlayPopVfxAt(tv.transform.position, colorId);
        }
    }

    public void PlayPopVfxAt(Vector3 pos, int colorId)
    {
        if (popVfxPrefab == null) return;

        var ps = (_vfxPool.Count > 0) ? _vfxPool.Dequeue() : Instantiate(popVfxPrefab, transform);
        ps.gameObject.SetActive(true);

        ps.transform.position = new Vector3(pos.x, pos.y, -5f);

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            rend.sortingLayerName = vfxSortingLayerName;
            rend.sortingOrder = vfxSortingOrder;
        }

        var inst = ps.GetComponent<PopVfxInstance>();
        if (inst != null && _dropsSpritesByColor != null &&
            colorId >= 0 && colorId < _dropsSpritesByColor.Length)
        {
            inst.SetDropsSprite(_dropsSpritesByColor[colorId]);
        }

        ps.Clear(true);
        ps.Play(true);

        float life = 0.6f;
        if (inst != null) life = inst.GetMaxLifetime();
        StartCoroutine(ReturnVfx(ps, life + 0.15f));
    }

    private IEnumerator ReturnVfx(ParticleSystem ps, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (ps == null) yield break;
        ps.gameObject.SetActive(false);
        _vfxPool.Enqueue(ps);
    }

    private void BuildDropsSpritesIfNeeded()
    {
        if (dropsBaseSprite == null || tileColorsById == null || tileColorsById.Length == 0) return;
        if (_dropsSpritesByColor != null && _dropsSpritesByColor.Length == tileColorsById.Length) return;

        _dropsSpritesByColor = new Sprite[tileColorsById.Length];
        for (int i = 0; i < tileColorsById.Length; i++)
            _dropsSpritesByColor[i] = CreateTintedSprite(dropsBaseSprite, tileColorsById[i], $"drop_{i}");
    }

    private static Sprite CreateTintedSprite(Sprite src, Color tint, string name)
    {
        Texture2D tex = src.texture;
        Rect r = src.rect;

        int w = Mathf.RoundToInt(r.width);
        int h = Mathf.RoundToInt(r.height);

        Color[] pixels = tex.GetPixels(
            Mathf.RoundToInt(r.x),
            Mathf.RoundToInt(r.y),
            w,
            h
        );

        for (int i = 0; i < pixels.Length; i++)
        {
            Color p = pixels[i];
            pixels[i] = new Color(p.r * tint.r, p.g * tint.g, p.b * tint.b, p.a);
        }

        Texture2D newTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        newTex.name = name;
        newTex.SetPixels(pixels);
        newTex.Apply(false, true);

        Sprite outSprite = Sprite.Create(newTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
        outSprite.name = name;
        return outSprite;
    }

    private void PlayBalloonPopVfxAt(Vector3 worldPos)
    {
        if (balloonPopVfxPrefab == null) return;

        var ps = Instantiate(balloonPopVfxPrefab, transform);
        ps.transform.position = new Vector3(worldPos.x, worldPos.y, -5f);

        var renderers = ps.GetComponentsInChildren<ParticleSystemRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sortingLayerName = vfxSortingLayerName;
            renderers[i].sortingOrder = balloonVfxSortingOrder;
        }

        ps.Play(true);
        Destroy(ps.gameObject, 2.0f);
    }

    public void PlayBalloonPopSfx()
    {
        if (sfxSource == null || balloonPopClip == null) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(balloonPopClip, balloonPopVolume);
    }

    public void PlayBombExplodeSfx()
    {
        if (sfxSource == null || bombExplodeClip == null) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        sfxSource.pitch = Random.Range(0.9f, 1.1f);
        sfxSource.PlayOneShot(bombExplodeClip, bombExplodeVolume);
    }

    private TileView GetTile()
    {
        return (_tilePool.Count > 0) ? _tilePool.Pop() : Instantiate(tilePrefab, transform);
    }

    private void ReturnTile(TileView tv)
    {
        if (tv == null) return;
        tv.SetHighlight(false);
        tv.SetActive(false);
        tv.transform.localScale = Vector3.one;
        _tilePool.Push(tv);
    }

    private SpriteRenderer GetBalloon()
    {
        var b = (_balloonPool.Count > 0) ? _balloonPool.Pop() : Instantiate(balloonPrefab, transform);
        b.transform.localScale = Vector3.one * balloonScale;
        return b;
    }

    private void ReturnBalloon(SpriteRenderer b)
    {
        if (b == null) return;
        b.gameObject.SetActive(false);
        _balloonPool.Push(b);
    }

    private Vector3 CellToWorld(int r, int c)
    {
        return new Vector3(origin.x + c * cellSize, origin.y + r * cellSize, 0f);
    }

    private int GetSortOrderForRow(int r)
    {
        return 10 + r;
    }

    private static float EaseInQuad(float t) => t * t;

    private void PlayLandSfx()
    {
        if (sfxSource == null || landClip == null) return;
        if (Time.unscaledTime < _nextLandTime) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        _nextLandTime = Time.unscaledTime + landCooldown;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(landClip, landVolume);
    }

    public void PlayInvalidSfx()
    {
        if (sfxSource == null || invalidClip == null) return;
        if (Time.unscaledTime < _nextInvalidTime) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        _nextInvalidTime = Time.unscaledTime + invalidCooldown;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(invalidClip, invalidVolume);
    }

    public void PlayClickSfx()
    {
        if (sfxSource == null || clickClip == null) return;
        if (!OptionsMenuUI.IsSfxOn()) return;

        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(clickClip, clickVolume);
    }

    public void CenterBoard(BoardModel model, Camera cam, float padding = 0.5f)
    {
        float w = (model.Config.cols - 1) * cellSize;
        float h = (model.Config.rows - 1) * cellSize;

        Vector3 boardCenter = new Vector3(w * 0.5f, h * 0.5f, 0f);
        Vector3 screenCenter = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, cam.nearClipPlane));
        screenCenter.z = 0f;

        origin = (Vector2)(screenCenter - boardCenter);
    }
}

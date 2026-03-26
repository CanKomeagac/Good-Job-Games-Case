using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public sealed class BoardController : MonoBehaviour
{
    [Header("Deadlock")]
    [SerializeField] private DeadlockUI deadlockUI;

    [Header("Level")]
    [SerializeField] private LevelDatabase database;
    [SerializeField] private int seed = 12345;

    [Header("References")]
    [SerializeField] private Camera cam;
    [SerializeField] private BoardView boardView;

    [Header("Click")]
    [SerializeField] private LayerMask tileLayer = ~0;

    [Header("UI")]
    [SerializeField] private TMP_Text movesText;
    [SerializeField] private TMP_Text aimText;
    [SerializeField] private CanvasGroup winPanel;
    [SerializeField] private CanvasGroup losePanel;

    [Header("Lose/Win Buttons")]
    [SerializeField] private string menuSceneName = "MainMenu";
    
    private bool _goalIsBalloons = true;


    private BoardModel _model;
    private GroupFinder _groupFinder;
    private BoardScanner _scanner;

    private readonly List<int> _group = new List<int>(128);
    private readonly List<int> _removedBalloonIdx = new List<int>(64);
    private IconLevel[] _iconLevels;

    private bool _busy;
    private int _movesRemaining;
    private int _balloonsRemaining;

    private void Awake()
    {
        if (deadlockUI != null)
            deadlockUI.ShuffleClicked += OnShuffleClicked;
        if (cam == null) cam = Camera.main;
        if (boardView == null) boardView = FindFirstObjectByType<BoardView>();
    }

    private void Start()
    {
        seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        if (tileLayer.value == 0)
            tileLayer = LayerMask.GetMask("Tiles");

        int idx = PlayerPrefs.GetInt("selected_level", 0);

        LevelData lv = null;
        if (database != null && database.levels != null && idx >= 0 && idx < database.levels.Length)
            lv = database.levels[idx];

        if (lv == null)
        {
            Debug.LogError("Error: Database not found");
            return;
        }

        InitLevel(lv);
    }

    private void InitLevel(LevelData lv)
    {
        _model = new BoardModel(lv.config, seed);
        _groupFinder = new GroupFinder(_model);
        _scanner = new BoardScanner(_model);
        _goalIsBalloons = lv.goalIsBalloons;

        _iconLevels = new IconLevel[_model.Config.Size];

        if (lv.useInitialCells && lv.initialCells != null && lv.initialCells.Length == _model.Config.Size)
            System.Array.Copy(lv.initialCells, _model.Cells, _model.Config.Size);
        else
            _model.FillRandom();

        if (lv.balloonCells != null)
        {
            for (int i = 0; i < lv.balloonCells.Count; i++)
            {
                int c = lv.balloonCells[i].x;
                int r = lv.balloonCells[i].y;
                if (!_model.InBounds(r, c)) continue;

                _model.Cells[_model.Index(r, c)] = BoardModel.BALLOON;
            }
        }

        _movesRemaining = Mathf.Max(0, lv.moves);
        _balloonsRemaining = _goalIsBalloons ? _model.CountBalloons() : 0;

        RefreshHUD();

        boardView.Build(_model);
        boardView.CenterBoard(_model, cam);
        _scanner.ComputeIconLevels(_iconLevels);
        boardView.CreateFromModel(_model, _iconLevels);

        SetPanel(winPanel, false);
        SetPanel(losePanel, false);
        
        CheckDeadlockAndShowPanel();
    }

    private void CheckDeadlockAndShowPanel()
    {
        if (deadlockUI == null) return;

        bool deadlocked = !_model.HasAnyMove_Min2();

        if (deadlocked)
        {
            _busy = true;               
            deadlockUI.SetVisible(true); 
        }
        else
        {
            deadlockUI.SetVisible(false);
            _busy = false;
        }
    }


    private void Update()
    {
        if (_busy) return;

        if (Input.GetMouseButtonDown(0))
            TryHandleClick();
    }

    private void TryHandleClick()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, tileLayer);
        if (hit.collider == null) return;

        TileView tv = hit.collider.GetComponent<TileView>();
        if (tv == null) return;

        int idx = tv.CurrentIndex;
        if (idx < 0 || idx >= _model.Config.Size) return;

        if (_model.Cells[idx] == BoardModel.BOMB)
        {
            boardView.PlayClickSfx();
            StartCoroutine(ExplodeBombRoutine(idx));
            return;
        }

        _groupFinder.FindGroup(idx, _group);

        if (_group.Count < 2)
        {
            boardView.PlayInvalidSfx();
            boardView.ShakeTile(idx);
            return;
        }

        boardView.PlayClickSfx();

        bool pulse = _group.Count >= 5;
        StartCoroutine(CollapseRoutine(pulse));
    }

    private IEnumerator ExplodeBombRoutine(int bombIdx)
    {
        _busy = true;
        boardView.PlayBombExplodeSfx();

        int r0 = _model.Row(bombIdx);
        int c0 = _model.Col(bombIdx);

        List<int> explode = new List<int>(9);
        List<int> removedBalloons = new List<int>(8);

        for (int r = r0 - 1; r <= r0 + 1; r++)
        {
            for (int c = c0 - 1; c <= c0 + 1; c++)
            {
                if (!_model.InBounds(r, c)) continue;

                int id = _model.Index(r, c);
                explode.Add(id);

                if (_model.Cells[id] == BoardModel.BALLOON)
                    removedBalloons.Add(id);
            }
        }

        if (removedBalloons.Count > 0)
        {
            _balloonsRemaining -= removedBalloons.Count;
            boardView.RemoveBalloonsInstant(removedBalloons);
        }

        boardView.RemoveInstant(explode);

        for (int i = 0; i < explode.Count; i++)
            _model.Cells[explode[i]] = BoardModel.EMPTY;

        BoardModel oldAfterRemoval = Snapshot(_model);

        _model.ApplyGravityAndRefill();

        if (!_model.HasAnyMove_Min2())
        {
            _busy = true;
            if (deadlockUI != null) deadlockUI.SetVisible(true);
            yield break;
        }

        _scanner.ComputeIconLevels(_iconLevels);
        yield return boardView.AnimateToModel(oldAfterRemoval, _model, _iconLevels);

        RefreshHUD();

        if (_balloonsRemaining <= 0)
        {
            SetPanel(winPanel, true);
            yield break;
        }

        if (_movesRemaining <= 0 && _balloonsRemaining > 0)
        {
            SetPanel(losePanel, true);
            yield break;
        }

        _busy = false;
    }

    private IEnumerator CollapseRoutine(bool withPulse)
    {
        _busy = true;

        if (withPulse)
            yield return boardView.PulseGroup(_group, 0.12f, 1.18f);

        _movesRemaining--;

        _removedBalloonIdx.Clear();
        int removedBalloons = _model.RemoveBalloonsAdjacentToGroup(_group, _removedBalloonIdx);
        if (removedBalloons > 0)
        {
            _balloonsRemaining -= removedBalloons;
            boardView.RemoveBalloonsInstant(_removedBalloonIdx);
        }

        bool makeBomb = _group.Count >= 7;
        int bombIdx = makeBomb ? _group[0] : -1;

        int colorId = _model.Cells[_group[0]];
        if (_group.Count <= 5 && colorId >= 0)
        {
            boardView.PopGroupVfx(_group, colorId);
        }

        List<int> toRemoveView = _group;
        List<int> tmpRemove = null;

        if (makeBomb)
        {
            tmpRemove = new List<int>(_group.Count);
            for (int i = 0; i < _group.Count; i++)
            {
                int id = _group[i];
                if (id == bombIdx) continue;
                tmpRemove.Add(id);
            }
            toRemoveView = tmpRemove;
        }

        boardView.RemoveInstant(toRemoveView);

        if (makeBomb)
        {
            for (int i = 0; i < _group.Count; i++)
            {
                int id = _group[i];
                if (id == bombIdx) continue;
                _model.Cells[id] = BoardModel.EMPTY;
            }
            _model.Cells[bombIdx] = BoardModel.BOMB;
        }
        else
        {
            _model.RemoveGroup(_group);
        }

        BoardModel oldAfterRemoval = Snapshot(_model);

        _model.ApplyGravityAndRefill();
        

        _scanner.ComputeIconLevels(_iconLevels);
        yield return boardView.AnimateToModel(oldAfterRemoval, _model, _iconLevels);
        

        _group.Clear();
        RefreshHUD();


        if (!_model.HasAnyMove_Min2())
        {
            _busy = true;
            if (deadlockUI != null) deadlockUI.SetVisible(true);
            yield break; 
        }
        _group.Clear();
        RefreshHUD();

        if (_goalIsBalloons)
        {
            if (_balloonsRemaining <= 0)
            {
                SetPanel(winPanel, true);
                _busy = true;
                yield break;
            }

            if (_movesRemaining <= 0 && _balloonsRemaining > 0)
            {
                SetPanel(losePanel, true);
                _busy = true;
                yield break;
            }
        }
        else
        {
            if (_movesRemaining <= 0)
            {
                SetPanel(losePanel, true);
                _busy = true;
                yield break;
            }
        }

        _busy = false;
    }

    private void OnShuffleClicked()
    {
        if (_busy == false) _busy = true;
        StartCoroutine(ShuffleRoutine());
    }

    private IEnumerator ShuffleRoutine()
    {
        if (deadlockUI != null)
            deadlockUI.SetVisible(false);


        BoardModel old = Snapshot(_model);

        _model.ShuffleDeterministicOnce();

        _scanner.ComputeIconLevels(_iconLevels);
        yield return boardView.AnimateToModel(old, _model, _iconLevels);


        if (!_model.HasAnyMove_Min2())
        {
            _busy = true;
            if (deadlockUI != null) deadlockUI.SetVisible(true);
            yield break;
        }

        _busy = false;
    }

    private void RefreshHUD()
    {
        if (movesText != null) movesText.text = $"{_movesRemaining}";

        if (aimText != null)
        {
            if (_goalIsBalloons)
                aimText.text = $"{_balloonsRemaining}";
            else
                aimText.text = $"-";

        }
    }


    private static BoardModel Snapshot(BoardModel source)
    {
        var snap = new BoardModel(source.Config, 0);
        System.Array.Copy(source.Cells, snap.Cells, source.Cells.Length);
        return snap;
    }

    private static void SetPanel(CanvasGroup cg, bool on)
    {
        if (cg == null) return;
        cg.gameObject.SetActive(on);
        cg.alpha = on ? 1 : 0;
        cg.interactable = on;
        cg.blocksRaycasts = on;
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    public void NextLevel()
    {
        int cur = PlayerPrefs.GetInt("selected_level", 0);
        int next = cur + 1;

        if (database == null || database.levels == null || database.levels.Length == 0)
            return;

        if (next >= database.levels.Length)
            next = 0;

        PlayerPrefs.SetInt("selected_level", next);
        PlayerPrefs.Save();

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    private void OnDestroy()
    {
        if (deadlockUI != null)
            deadlockUI.ShuffleClicked -= OnShuffleClicked;
    }

}

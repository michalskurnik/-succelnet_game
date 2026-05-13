using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    [SerializeField] LevelData levelData;
    [SerializeField] float tileSize = 1f;
    [SerializeField] float gap = 0.05f;
    [SerializeField] float showDuration = 5f;

    const int Size = 5;
    Tile[,] _tiles = new Tile[Size, Size];
    static Sprite _tileSprite;

    int _movesLeft;
    bool _solveActive;

    TextMeshProUGUI _phaseLabel;
    TextMeshProUGUI _movesText;
    GameObject      _winOverlay;
    Transform       _winPanel;
    GameObject      _gameOverOverlay;
    Transform       _gameOverPanel;

    Tile _selectedTile;

    // ── Lifecycle ──────────────────────────────────────────────

    void OnEnable()  => Tile.OnTileClicked += HandleTileClicked;
    void OnDisable() => Tile.OnTileClicked -= HandleTileClicked;

    void Start()
    {
        BuildGrid();
        CreateUI();
        if (levelData == null) { Debug.LogWarning("GridManager: no LevelData assigned."); return; }
        StartCoroutine(RunGame());
    }

    // ── Game Flow ──────────────────────────────────────────────

    IEnumerator RunGame()
    {
        // PHASE 1 — SHOW
        ApplyPattern(levelData.GetTarget);
        SetPhaseLabel("Remember the pattern!");

        yield return new WaitForSeconds(showDuration);

        // PHASE 2 — SHUFFLE
        ApplyPattern((r, c) => TileType.Empty);
        Shuffle();
        SetPhaseLabel("Your turn!");

        yield return new WaitForSeconds(1.5f);

        // PHASE 3 — SOLVE
        _phaseLabel.gameObject.SetActive(false);
        _movesLeft = levelData.maxMoves;
        _solveActive = true;
        _movesText.gameObject.SetActive(true);
        UpdateMovesUI();
        SetAllInteractable(true);
    }

    // ── Show / Shuffle helpers ─────────────────────────────────

    void ApplyPattern(System.Func<int, int, TileType> getter)
    {
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                _tiles[r, c].Init(getter(r, c));
    }

    void Shuffle()
    {
        var types = new List<TileType>();
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
            {
                var t = levelData.GetTarget(r, c);
                if (t != TileType.Empty) types.Add(t);
            }

        var positions = new List<(int r, int c)>();
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                positions.Add((r, c));

        for (int i = positions.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (positions[i], positions[j]) = (positions[j], positions[i]);
        }

        for (int i = 0; i < positions.Count; i++)
        {
            var type = i < types.Count ? types[i] : TileType.Empty;
            _tiles[positions[i].r, positions[i].c].Init(type);
        }
    }

    void SetAllInteractable(bool v)
    {
        foreach (var tile in _tiles) tile.SetInteractable(v);
    }

    // ── Solve Phase ────────────────────────────────────────────

    void HandleTileClicked(Tile clicked)
    {
        if (!_solveActive) return;

        if (_selectedTile == null)
        {
            if (!clicked.IsEmpty)
            {
                _selectedTile = clicked;
                clicked.SetSelected(true);
            }
        }
        else if (clicked == _selectedTile)
        {
            _selectedTile.SetSelected(false);
            _selectedTile = null;
        }
        else if (clicked.IsEmpty)
        {
            clicked.Init(_selectedTile.Type);
            _selectedTile.Init(TileType.Empty);
            _selectedTile = null;

            _movesLeft--;
            UpdateMovesUI();

            if (CheckWin())
            {
                _solveActive = false;
                SetAllInteractable(false);
                _movesText.gameObject.SetActive(false);
                StartCoroutine(AnimateOverlayIn(_winOverlay, _winPanel));
                return;
            }

            if (_movesLeft <= 0)
            {
                _solveActive = false;
                SetAllInteractable(false);
                _movesText.gameObject.SetActive(false);
                StartCoroutine(AnimateOverlayIn(_gameOverOverlay, _gameOverPanel));
            }
        }
        else
        {
            _selectedTile.SetSelected(false);
            _selectedTile = clicked;
            clicked.SetSelected(true);
        }
    }

    bool CheckWin()
    {
        int mismatches = 0;
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
            {
                var current = _tiles[r, c].Type;
                var target  = levelData.GetTarget(r, c);
                if (current != target)
                {
                    mismatches++;
                    Debug.Log($"MISMATCH [{r},{c}] current={current} target={target}");
                }
            }
        Debug.Log(mismatches == 0 ? "CheckWin → WIN!" : $"CheckWin → NOT YET ({mismatches} wrong)");
        return mismatches == 0;
    }

    // ── Overlay Animation ──────────────────────────────────────

    IEnumerator AnimateOverlayIn(GameObject overlay, Transform panel)
    {
        overlay.SetActive(true);
        panel.localScale = Vector3.zero;

        float elapsed = 0f, duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            panel.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, elapsed / duration);
            yield return null;
        }
        panel.localScale = Vector3.one;
    }

    // ── Win ────────────────────────────────────────────────────

    void PlayAgain()
    {
        StopAllCoroutines();
        _winOverlay.SetActive(false);
        _gameOverOverlay.SetActive(false);
        _phaseLabel.gameObject.SetActive(false);
        _movesText.gameObject.SetActive(false);
        _solveActive  = false;
        _selectedTile = null;
        SetAllInteractable(false);
        ApplyPattern((r, c) => TileType.Empty);
        StartCoroutine(RunGame());
    }

    // ── Game Over ──────────────────────────────────────────────

    void WatchAd()
    {
        _gameOverOverlay.SetActive(false);
        _movesLeft += 5;
        _solveActive = true;
        _movesText.gameObject.SetActive(true);
        UpdateMovesUI();
        SetAllInteractable(true);
    }

    void RestartLevel()
    {
        StopAllCoroutines();
        _gameOverOverlay.SetActive(false);
        _winOverlay.SetActive(false);
        _phaseLabel.gameObject.SetActive(false);
        _movesText.gameObject.SetActive(false);
        _solveActive  = false;
        _selectedTile = null;
        SetAllInteractable(false);
        ApplyPattern((r, c) => TileType.Empty);
        StartCoroutine(RunGame());
    }

    // ── UI ─────────────────────────────────────────────────────

    void CreateUI()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        var ct = canvas.transform;

        _phaseLabel = MakeLabel(ct, "PhaseLabel",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -80f), new Vector2(800f, 120f), 56, Color.black);
        _phaseLabel.gameObject.SetActive(false);

        _movesText = MakeLabel(ct, "MovesText",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -40f), new Vector2(400f, 80f), 60, Color.black);
        _movesText.gameObject.SetActive(false);

        CreateWinPanel(canvas);
        CreateGameOverPanel(canvas);
    }

    void CreateWinPanel(Canvas canvas)
    {
        // Full-screen overlay — green tint
        var overlayGo = new GameObject("WinOverlay");
        overlayGo.transform.SetParent(canvas.transform, false);
        var overlayRt = overlayGo.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        overlayGo.AddComponent<Image>().color = new Color(0f, 0.08f, 0f, 0.72f);
        _winOverlay = overlayGo;

        // Card panel
        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(overlayGo.transform, false);
        var panelRt = panelGo.AddComponent<RectTransform>();
        panelRt.anchorMin        = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax        = new Vector2(0.5f, 0.5f);
        panelRt.pivot            = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta        = new Vector2(620f, 380f);
        panelGo.AddComponent<Image>().color = new Color(0.05f, 0.22f, 0.05f, 1f);
        _winPanel = panelGo.transform;

        var pt = panelGo.transform;

        var title = MakeLabel(pt, "Title",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 90f), new Vector2(580f, 130f), 68, new Color(0.7f, 1f, 0.35f));
        title.outlineWidth = 0f;
        title.text = "Level Complete!";

        MakeButton(pt, "PlayAgainButton",
            new Vector2(0f, -70f), new Vector2(460f, 110f),
            "Play Again",
            btnColor:       new Color(0.15f, 0.65f, 0.15f),
            highlightColor: new Color(0.25f, 0.85f, 0.25f),
            pressColor:     new Color(0.08f, 0.45f, 0.08f),
            textColor:      Color.white,
            onClick:        PlayAgain);

        overlayGo.SetActive(false); // deactivate AFTER children are built so Awake() fires
    }

    void CreateGameOverPanel(Canvas canvas)
    {
        // Full-screen semi-transparent overlay
        var overlayGo = new GameObject("GameOverOverlay");
        overlayGo.transform.SetParent(canvas.transform, false);
        var overlayRt = overlayGo.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        overlayGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
        _gameOverOverlay = overlayGo;

        // Card panel
        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(overlayGo.transform, false);
        var panelRt = panelGo.AddComponent<RectTransform>();
        panelRt.anchorMin        = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax        = new Vector2(0.5f, 0.5f);
        panelRt.pivot            = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta        = new Vector2(620f, 440f);
        panelGo.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 1f);
        _gameOverPanel = panelGo.transform;

        var pt = panelGo.transform;

        var title = MakeLabel(pt, "Title",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 130f), new Vector2(580f, 110f), 62, Color.white);
        title.outlineWidth = 0f;
        title.text = "Out of moves!";

        MakeButton(pt, "WatchAdButton",
            new Vector2(0f, 20f), new Vector2(520f, 110f),
            "Watch Ad  (+5 moves)",
            btnColor:       new Color(0.95f, 0.75f, 0.05f),
            highlightColor: new Color(1.00f, 0.90f, 0.25f),
            pressColor:     new Color(0.72f, 0.55f, 0.00f),
            textColor:      new Color(0.10f, 0.06f, 0.00f),
            onClick:        WatchAd);

        MakeButton(pt, "TryAgainButton",
            new Vector2(0f, -110f), new Vector2(520f, 110f),
            "Try Again",
            btnColor:       new Color(0.45f, 0.45f, 0.45f),
            highlightColor: new Color(0.62f, 0.62f, 0.62f),
            pressColor:     new Color(0.30f, 0.30f, 0.30f),
            textColor:      Color.white,
            onClick:        RestartLevel);

        overlayGo.SetActive(false); // deactivate AFTER children are built so Awake() fires
    }

    TextMeshProUGUI MakeLabel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin        = anchorMin;
        rt.anchorMax        = anchorMax;
        rt.pivot            = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize     = fontSize;
        tmp.alignment    = TextAlignmentOptions.Center;
        tmp.color        = color;
        tmp.outlineWidth = 0.15f;
        tmp.outlineColor = new Color(0f, 0f, 0f, 0.6f);
        tmp.text         = "";
        return tmp;
    }

    void MakeButton(Transform parent, string name,
        Vector2 pos, Vector2 size, string label,
        Color btnColor, Color highlightColor, Color pressColor, Color textColor,
        UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;

        var img = go.AddComponent<Image>();
        img.color = Color.white;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var c = ColorBlock.defaultColorBlock;
        c.normalColor      = btnColor;
        c.highlightedColor = highlightColor;
        c.pressedColor     = pressColor;
        c.selectedColor    = btnColor;
        c.colorMultiplier  = 1f;
        btn.colors = c;
        btn.onClick.AddListener(onClick);

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        var lrt = labelGo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = 44;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = textColor;
    }

    void SetPhaseLabel(string text)
    {
        _phaseLabel.text = text;
        _phaseLabel.gameObject.SetActive(true);
    }

    void UpdateMovesUI() => _movesText?.SetText("Moves: {0}", _movesLeft);

    // ── Grid Builder ───────────────────────────────────────────

    void BuildGrid()
    {
        EnsureSprite();
        float step   = tileSize + gap;
        float offset = (Size - 1) * step * 0.5f;

        for (int row = 0; row < Size; row++)
            for (int col = 0; col < Size; col++)
            {
                var pos = new Vector3(col * step - offset, row * step - offset, 0f);
                var go  = new GameObject($"Tile_{row}_{col}");
                go.transform.SetParent(transform);
                go.transform.localPosition = pos;
                go.transform.localScale    = Vector3.one * tileSize;

                go.AddComponent<SpriteRenderer>().sprite = _tileSprite;
                go.AddComponent<BoxCollider2D>();

                var tile = go.AddComponent<Tile>();
                tile.Init(TileType.Empty);
                _tiles[row, col] = tile;
            }
    }

    static void EnsureSprite()
    {
        if (_tileSprite != null) return;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        _tileSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
    }
}

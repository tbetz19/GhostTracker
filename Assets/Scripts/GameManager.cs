using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Settings")]
    public int turnBudget = 10;

    int _gameNumber = 1;
    int _captures = 0;
    int _attempts = 0;
    int _bestTurn = 999;
    int _currentTurn = 0;
    bool _gameOver = false;
    bool _busy = false;
    bool _captureMode = false;

    Vector2Int _probeCell;

    TMP_Text _lblTitle, _lblSensor, _lblTopCell, _lblStats, _lblStatus;
    Image _entropyFill;
    Button[] _cellButtons;

    readonly Color _colRed = new Color(0.90f, 0.27f, 0.27f);
    readonly Color _colOrange = new Color(0.94f, 0.63f, 0.18f);
    readonly Color _colGreen = new Color(0.30f, 0.80f, 0.47f);

    void Awake() => Instance = this;

    void Start()
    {
        EnsureEventSystem();
        BuildUI();
        StartNewGame();
    }

    void StartNewGame()
    {
        _currentTurn = 0;
        _gameOver = false;
        _captureMode = false;
        _probeCell = new Vector2Int(GridManager.Width / 2, GridManager.Height / 2);

        GhostController.Instance.SpawnGhost();
        HMMAgent.Instance.InitializeBelief();

        RefreshHeatMap();
        RefreshUI();
        EntropyLogger.Instance.Record(0, HMMAgent.Instance.GetEntropy());
        SetStatus("Click a cell to probe it, then press Capture! when ready.");
    }

    public void ToggleCaptureMode()
    {
        _captureMode = !_captureMode;
        SetStatus(_captureMode
            ? "Capture mode ON — click the cell you think the ghost is in."
            : "Probe mode — click a cell to get a sensor reading.");
    }

    public void OnCellClicked(int x, int y)
    {
        if (_gameOver || _busy) return;

        if (_captureMode)
        {
            _attempts++;
            Vector2Int guess = new Vector2Int(x, y);
            Vector2Int actual = GhostController.Instance.Position;
            bool hit = (guess == actual);

            if (hit)
            {
                _captures++;
                if (_currentTurn < _bestTurn) _bestTurn = _currentTurn;
                SetStatus($"HIT! Ghost was at ({actual.x},{actual.y}). Caught in {_currentTurn} turns!");
            }
            else
            {
                SetStatus($"MISS. Ghost was at ({actual.x},{actual.y}), you guessed ({guess.x},{guess.y}).");
            }

            GhostReveal.Instance.Reveal(actual, guess, hit);
            EndGame(captured: hit);
            _captureMode = false;
        }
        else
        {
            _probeCell = new Vector2Int(x, y);
            StartCoroutine(TakeTurn());
        }
    }

    IEnumerator TakeTurn()
    {
        _busy = true;
        _currentTurn++;

        GhostController.Instance.MoveGhost();

        string emission = GhostController.Instance.GetSensorReading(_probeCell);

        HMMAgent.Instance.UpdateBelief(emission, _probeCell);

        RefreshHeatMap();
        FlashSensorColor(emission);
        RefreshUI();
        EntropyLogger.Instance.Record(_currentTurn, HMMAgent.Instance.GetEntropy());

        if (_currentTurn >= turnBudget)
        {
            yield return new WaitForSeconds(0.5f);
            EndGame(captured: false);
        }

        _busy = false;
        yield return null;
    }

    void EndGame(bool captured)
    {
        _gameOver = true;
        EntropyLogger.Instance.PrintSummary();
        RefreshUI();
        StartCoroutine(AutoRestart());
    }

    IEnumerator AutoRestart()
    {
        yield return new WaitForSeconds(2.5f);
        _gameNumber++;
        StartNewGame();
    }

    void RefreshHeatMap()
    {
        float maxBelief = 0f;
        for (int x = 0; x < GridManager.Width; x++)
            for (int y = 0; y < GridManager.Height; y++)
                if (HMMAgent.Instance.Belief[x, y] > maxBelief)
                    maxBelief = HMMAgent.Instance.Belief[x, y];

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                float t = maxBelief > 0f
                    ? HMMAgent.Instance.Belief[x, y] / maxBelief
                    : 0f;

                Color cold = new Color(0.07f, 0.07f, 0.18f);
                Color hot = new Color(0.20f, 0.85f, 0.45f);

                GridManager.Instance.CellObjects[x, y]
                    .GetComponent<SpriteRenderer>().color = Color.Lerp(cold, hot, t);
            }
        }

        Vector2Int best = HMMAgent.Instance.GetBestGuess();
        GridManager.Instance.CellObjects[best.x, best.y]
            .GetComponent<SpriteRenderer>().color = new Color(0.85f, 1f, 0.88f);
    }

    void FlashSensorColor(string emission)
    {
        Color c = emission == "RED" ? _colRed
                : emission == "ORANGE" ? _colOrange
                : _colGreen;

        _lblSensor.text = $"Sensor: {emission} — {SensorDescription(emission)}";
        _lblSensor.color = c;
    }

    string SensorDescription(string e)
    {
        if (e == "RED") return "ghost is close!";
        if (e == "ORANGE") return "ghost is nearby.";
        return "ghost is far away.";
    }

    void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = canvasGO.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var panel = MakePanel(canvasGO.transform,
            new Vector2(300, 700), new Vector2(1f, 0.5f), new Vector2(-160f, -120f));

        float y = 300f;

        _lblTitle = MakeLabel(panel.transform, new Vector2(0, y), 24, Color.white, true);
        _lblTitle.text = "Ghost Tracker  ·  CST-415";
        y -= 44f;

        MakeHRule(panel.transform, new Vector2(0, y)); y -= 36f;

        _lblSensor = MakeLabel(panel.transform, new Vector2(0, y), 20, _colGreen, false);
        _lblSensor.text = "Sensor: waiting...";
        y -= 44f;

        _lblTopCell = MakeLabel(panel.transform, new Vector2(0, y), 20,
            new Color(0.85f, 0.85f, 1f), false);
        _lblTopCell.text = "Top cell: —";
        y -= 36f;

        var entropyBg = MakeRect(panel.transform,
            new Vector2(0, y), new Vector2(260f, 14f),
            new Color(0.15f, 0.15f, 0.30f));
        y -= 22f;

        var entropyLabel = MakeLabel(panel.transform, new Vector2(0, y), 16,
            new Color(0.5f, 0.5f, 0.7f), false);
        entropyLabel.text = "Belief entropy";
        y -= 44f;

        var fillGO = new GameObject("EntropyFill");
        fillGO.transform.SetParent(entropyBg.transform, false);
        var fillRT = fillGO.AddComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0f, 0f);
        fillRT.anchorMax = new Vector2(0f, 1f);
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        fillRT.sizeDelta = new Vector2(260f, 0f);
        _entropyFill = fillGO.AddComponent<Image>();
        _entropyFill.color = new Color(0.30f, 0.80f, 0.47f);

        MakeHRule(panel.transform, new Vector2(0, y)); y -= 36f;

        _lblStats = MakeLabel(panel.transform, new Vector2(0, y), 18,
            new Color(0.75f, 0.75f, 0.95f), false);
        _lblStats.text = "Game 1  |  Captures: 0 / 0";
        y -= 36f;

        _lblStatus = MakeLabel(panel.transform, new Vector2(0, y), 17,
            new Color(1f, 0.85f, 0.35f), false);
        _lblStatus.enableWordWrapping = true;
        _lblStatus.rectTransform.sizeDelta = new Vector2(260f, 80f);
        y -= 100f;

        MakeButton(panel.transform, "Capture!", new Vector2(0, y),
            () => ToggleCaptureMode(),
            new Color(0.20f, 0.65f, 0.35f));
        y -= 54f;

        MakeButton(panel.transform, "Reset Episode", new Vector2(0, y),
            () => { if (!_busy) { _gameOver = true; _gameNumber++; StartNewGame(); } },
            new Color(0.18f, 0.18f, 0.35f));

        BuildGridButtons(canvasGO.transform);
    }

    void BuildGridButtons(Transform canvasParent)
    {
        _cellButtons = new Button[GridManager.Width * GridManager.Height];
        Camera cam = Camera.main;
        int idx = 0;

        float cellPx = GridManager.CellSize *
            (Screen.height / (cam.orthographicSize * 2f));

        for (int x = 0; x < GridManager.Width; x++)
        {
            for (int y = 0; y < GridManager.Height; y++)
            {
                int cx = x, cy = y;

                Vector3 world = GridManager.GridToWorld(cx, cy);
                Vector3 screen = cam.WorldToScreenPoint(world);

                var go = new GameObject($"CellBtn_{cx}_{cy}");
                go.transform.SetParent(canvasParent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin =
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cellPx * 0.92f, cellPx * 0.92f);
                rt.anchoredPosition = new Vector2(screen.x, screen.y);

                var img = go.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0f);

                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => OnCellClicked(cx, cy));

                _cellButtons[idx++] = btn;

                if (y == 0)
                {
                    var colLbl = new GameObject($"ColLabel_{cx}");
                    colLbl.transform.SetParent(canvasParent, false);
                    var clRT = colLbl.AddComponent<RectTransform>();
                    clRT.anchorMin =
                    clRT.anchorMax = new Vector2(0f, 0f);
                    clRT.pivot = new Vector2(0.5f, 1f);
                    clRT.sizeDelta = new Vector2(cellPx, 40f);
                    clRT.anchoredPosition = new Vector2(screen.x, screen.y - cellPx * 0.55f - 8f);
                    var clT = colLbl.AddComponent<TextMeshProUGUI>();
                    clT.text = cx.ToString();
                    clT.fontSize = 20f;
                    clT.fontStyle = FontStyles.Bold;
                    clT.alignment = TextAlignmentOptions.Center;
                    clT.color = new Color(0.7f, 0.7f, 1f);
                }

                if (x == 0)
                {
                    var rowLbl = new GameObject($"RowLabel_{cy}");
                    rowLbl.transform.SetParent(canvasParent, false);
                    var rlRT = rowLbl.AddComponent<RectTransform>();
                    rlRT.anchorMin =
                    rlRT.anchorMax = new Vector2(0f, 0f);
                    rlRT.pivot = new Vector2(1f, 0.5f);
                    rlRT.sizeDelta = new Vector2(40f, cellPx);
                    rlRT.anchoredPosition = new Vector2(screen.x - cellPx * 0.55f - 8f, screen.y);
                    var rlT = rowLbl.AddComponent<TextMeshProUGUI>();
                    rlT.text = cy.ToString();
                    rlT.fontSize = 20f;
                    rlT.fontStyle = FontStyles.Bold;
                    rlT.alignment = TextAlignmentOptions.Center;
                    rlT.color = new Color(0.7f, 0.7f, 1f);
                }
            }
        }
    }

    void RefreshUI()
    {
        _lblTitle.text = $"Ghost Tracker  ·  Turn {_currentTurn} / {turnBudget}";

        Vector2Int best = HMMAgent.Instance.GetBestGuess();
        float bestP = HMMAgent.Instance.Belief[best.x, best.y] * 100f;
        _lblTopCell.text = $"Top cell: ({best.x},{best.y})  {bestP:F1}%";

        float entropy = HMMAgent.Instance.GetEntropy();
        float maxEntropy = Mathf.Log(GridManager.Width * GridManager.Height, 2f);
        float fillFrac = Mathf.Clamp01(entropy / maxEntropy);
        _entropyFill.rectTransform.sizeDelta = new Vector2(260f * fillFrac, 0f);

        string best_t = _bestTurn == 999 ? "—" : _bestTurn.ToString();
        _lblStats.text = $"Game {_gameNumber}  |  Captures: {_captures} / {_attempts}  |  Best: {best_t}";
    }

    void SetStatus(string msg) => _lblStatus.text = msg;

    GameObject MakePanel(Transform parent, Vector2 size, Vector2 anchor, Vector2 pos)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchorMin =
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.07f, 0.07f, 0.15f, 0.95f);
        return go;
    }

    TMP_Text MakeLabel(Transform parent, Vector2 pos, float size, Color color, bool bold)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260f, 36f);
        rt.anchorMin =
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.alignment = TextAlignmentOptions.Left;
        return t;
    }

    void MakeButton(Transform parent, string label, Vector2 pos,
                    UnityEngine.Events.UnityAction onClick, Color bg)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260f, 46f);
        rt.anchorMin =
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = bg;
        cb.highlightedColor = bg * 1.3f;
        cb.pressedColor = bg * 0.8f;
        btn.colors = cb;
        img.color = bg;
        btn.onClick.AddListener(onClick);

        var txtGO = new GameObject("Text");
        txtGO.transform.SetParent(go.transform, false);
        var trt = txtGO.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin =
        trt.offsetMax = Vector2.zero;
        var t = txtGO.AddComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 17f;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
    }

    void MakeHRule(Transform parent, Vector2 pos)
    {
        var go = new GameObject("HRule");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260f, 1f);
        rt.anchorMin =
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.25f, 0.25f, 0.45f);
    }

    RectTransform MakeRect(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject("Rect");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchorMin =
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.color = color;
        return rt;
    }
}
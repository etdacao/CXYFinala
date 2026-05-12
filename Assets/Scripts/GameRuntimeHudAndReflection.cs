using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 运行时生成 HUD（局时、回合、余额、家务累计、当前角色）、家务报酬选择弹窗、结束反思面板。
/// </summary>
[DefaultExecutionOrder(-250)]
public class GameRuntimeHudAndReflection : MonoBehaviour
{
    public static GameRuntimeHudAndReflection Instance { get; private set; }

    [Header("Учёт для итогов (分母/分子)")]
    public float RecordedWorkIncome { get; private set; }
    public float RecordedHouseholdPay { get; private set; }

    Text _hudMatch;
    Text _hudTurn;
    Text _hudBank;
    Text _hudHousehold;
    Text _hudActive;

    GameObject _payRoot;
    Text _payTitle;
    Text _payStats;
    PlayerMovement _paySubject;

    GameObject _reflectionRoot;
    Text _reflectionBody;

    Font _font;
    [Tooltip("若 Unity 内置字体加载失败，拖任意 .ttf 字体资源到这里，HUD 即可显示")]
    [SerializeField] Font hudFontOverride;

    [Tooltip("在 Canvas 之外再画一层 ImGui 顶栏，防止 UI 字体/层级导致完全看不见（会与 Canvas 重复，仅排查问题时开）")]
    [SerializeField] bool drawOnGuiHudBackup;

    bool _hudOnGuiFallback;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ResolveHudFont();

        BuildHud();
        BuildPayPanel();
        BuildReflectionPanel();
    }

    void ResolveHudFont()
    {
        if (hudFontOverride != null)
        {
            _font = hudFontOverride;
            _hudOnGuiFallback = false;
            return;
        }

        _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (_font == null)
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (_font == null)
        {
            foreach (var prefer in new[] { "Microsoft YaHei", "SimHei", "Segoe UI", "Arial" })
            {
                try
                {
                    _font = Font.CreateDynamicFontFromOSFont(prefer, 20);
                }
                catch
                {
                    /* ignored */
                }

                if (_font != null)
                    break;
            }
        }

        if (_font == null)
        {
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                if (installed != null && installed.Length > 0)
                    _font = Font.CreateDynamicFontFromOSFont(installed[0], 20);
            }
            catch
            {
                /* ignored */
            }
        }

        if (_font == null && GUI.skin != null && GUI.skin.font != null)
            _font = GUI.skin.font;

        _hudOnGuiFallback = _font == null;
        if (_hudOnGuiFallback)
            Debug.LogWarning("[GameRuntimeHudAndReflection] 未找到 UI 字体：已启用左上角 OnGUI 备用 HUD。请在 DualPlayerRuntime 上为 GameRuntimeHudAndReflection 指定 hudFontOverride（例如 TextMesh Pro 自带的 LiberationSans.ttf）。");
    }

    void OnGUI()
    {
        if (GameSession.MatchEnded)
            return;
        if (!(_hudOnGuiFallback || drawOnGuiHudBackup))
            return;

        var lines = BuildHudLinesForDisplay();
        var pad = 10;
        var w = Mathf.Min(Screen.width - pad * 2, 1680f);
        var area = new Rect((Screen.width - w) * 0.5f, pad, w, 140);
        GUI.depth = -1000;
        GUI.Box(area, GUIContent.none);
        GUI.Label(new Rect(area.x + 8, area.y + 6, area.width - 16, area.height - 12), lines, GuiHudStyle());
    }

    static GUIStyle _guiHudStyle;

    static GUIStyle GuiHudStyle()
    {
        if (_guiHudStyle != null)
            return _guiHudStyle;
        _guiHudStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
        return _guiHudStyle;
    }

    void Start()
    {
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr != null)
            mgr.OnMatchEnded += OnMatchEndedHandler;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr != null)
            mgr.OnMatchEnded -= OnMatchEndedHandler;
    }

    void Update()
    {
        RefreshHud();
    }

    public void RecordWorkIncome(float delta)
    {
        if (delta > 0f)
            RecordedWorkIncome += delta;
    }

    public void NotifyHouseholdChoreCompleted(PlayerMovement who)
    {
        if (GameSession.MatchEnded)
            return;

        _paySubject = who != null ? who : GamePlayerSwitchManager.Instance?.ActivePlayer;
        if (_paySubject == null)
            return;

        GameSession.GameplayInputLocked = true;
        _payRoot.SetActive(true);
        if (_payTitle != null)
            _payTitle.text = "家务已完成：是否从银行支付报酬？\n（0 / 5 / 10 元）";
        if (_payStats != null)
            _payStats.text = $"从银行支付家务（累计）：{RecordedHouseholdPay:0.#} 元";
    }

    void OnMatchEndedHandler()
    {
        GameSession.GameplayInputLocked = false;
        _payRoot.SetActive(false);
        ShowReflection();
    }

    void RefreshHud()
    {
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr == null)
        {
            if (_hudMatch != null)
                _hudMatch.text = "未找到 GamePlayerSwitchManager";
            if (_hudTurn != null)
                _hudTurn.text = "";
            if (_hudBank != null)
                _hudBank.text = $"银行：{GameSession.BankBalance:F2} 元";
            if (_hudHousehold != null)
                _hudHousehold.text = $"家务支付累计：{RecordedHouseholdPay:0.#} 元";
            if (_hudActive != null)
                _hudActive.text = "";
            return;
        }

        if (_hudMatch != null)
            _hudMatch.text = $"局时剩余：{Mathf.Max(0f, mgr.MatchTimeRemaining):0}s / {mgr.matchDurationSeconds:0}s";

        if (_hudTurn != null)
            _hudTurn.text = $"当前角色剩余：{Mathf.Max(0f, mgr.TurnTimeRemaining):0}s";

        if (_hudBank != null)
            _hudBank.text = $"银行余额：{GameSession.BankBalance:F2} 元";

        if (_hudHousehold != null)
            _hudHousehold.text = $"从银行支付家务（累计）：{RecordedHouseholdPay:0.#} 元";

        if (_hudActive != null)
        {
            var a = mgr.ActivePlayer;
            _hudActive.text = a != null ? $"操作中：{a.gameObject.name}" : "操作中：—";
        }
    }

    string BuildHudLinesForDisplay()
    {
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr == null)
        {
            return "未找到 GamePlayerSwitchManager：请场景里保留 DualPlayerRuntime 或依赖启动时自动创建。\n" +
                   $"银行余额：{GameSession.BankBalance:F2} 元\n" +
                   $"从银行支付家务（累计）：{RecordedHouseholdPay:0.#} 元";
        }

        var a = mgr.ActivePlayer;
        return
            $"局时剩余：{Mathf.Max(0f, mgr.MatchTimeRemaining):0}s / {mgr.matchDurationSeconds:0}s\n" +
            $"当前角色剩余：{Mathf.Max(0f, mgr.TurnTimeRemaining):0}s\n" +
            $"银行余额：{GameSession.BankBalance:F2} 元\n" +
            $"从银行支付家务（累计）：{RecordedHouseholdPay:0.#} 元\n" +
            $"操作中：{(a != null ? a.gameObject.name : "—")}";
    }

    void ApplyHouseholdPay(int requestedYuan)
    {
        if (_paySubject == null)
            return;

        var pay = Mathf.Min(requestedYuan, GameSession.BankBalance);
        GameSession.BankBalance -= pay;
        RecordedHouseholdPay += pay;

        ClosePayModal();
    }

    void ClosePayModal()
    {
        GameSession.GameplayInputLocked = false;
        _payRoot.SetActive(false);
        _paySubject = null;
    }

    void ShowReflection()
    {
        GameSession.GameplayInputLocked = true;
        _reflectionRoot.SetActive(true);

        var totalInflow = GameSession.InitialBankBalance + RecordedWorkIncome;

        var ratio = totalInflow > 0.01f
            ? RecordedHouseholdPay / totalInflow * 100f
            : 0f;
        var rating = FairnessLabel(ratio);

        if (_reflectionBody != null)
        {
            _reflectionBody.text =
                "—— 反思面板 ——\n\n" +
                $"开局银行资金：{GameSession.InitialBankBalance:0.#} 元\n" +
                $"办公区累计入账：{RecordedWorkIncome:0.#} 元\n" +
                $"当前银行余额：{GameSession.BankBalance:0.#} 元\n" +
                $"从银行支付家务（累计）：{RecordedHouseholdPay:0.#} 元\n\n" +
                $"家务支出 / (开局资金 + 办公入账) ≈ {ratio:0.#}%\n" +
                $"公平度评级：{rating}\n\n" +
                "劳动价值由谁定义？再生产劳动在账面中的可见性，往往取决于你是否为自己计价。";
        }
    }

    static string FairnessLabel(float householdPercentOfWork)
    {
        if (householdPercentOfWork >= 50f) return "较高（家务报酬占工作收入比重高）";
        if (householdPercentOfWork >= 20f) return "中等";
        return "偏低（家务几乎不进入“工资”叙事）";
    }

    void BuildHud()
    {
        var canvas = NewCanvas("GameHudCanvas", 4000);

        var panel = new GameObject("TopBar");
        panel.transform.SetParent(canvas.transform, false);
        var prt = panel.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 1f);
        prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0f, 0f);
        prt.sizeDelta = new Vector2(1680f, 104f);
        panel.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);

        var row = new GameObject("Row");
        row.transform.SetParent(panel.transform, false);
        var rowRt = row.AddComponent<RectTransform>();
        rowRt.anchorMin = Vector2.zero;
        rowRt.anchorMax = Vector2.one;
        rowRt.offsetMin = new Vector2(12, 8);
        rowRt.offsetMax = new Vector2(-12, -8);
        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 20f;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;

        _hudMatch = NewHudRowText(row.transform, "HudMatch", 20);
        _hudTurn = NewHudRowText(row.transform, "HudTurn", 20);
        _hudBank = NewHudRowText(row.transform, "HudBank", 20);
        _hudHousehold = NewHudRowText(row.transform, "HudHouse", 20);
        _hudActive = NewHudRowText(row.transform, "HudActive", 20);
        RefreshHud();
    }

    void BuildPayPanel()
    {
        var canvas = NewCanvas("PayChoiceCanvas", 5000);
        _payRoot = canvas.gameObject;

        var dim = NewPanel(canvas.transform, "Dim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var img = dim.GetComponent<Image>();
        img.color = new Color(0, 0, 0, 0.55f);

        var box = NewPanel(canvas.transform, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 280));
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.anchoredPosition = Vector2.zero;
        var boxImg = box.GetComponent<Image>();
        boxImg.color = new Color(0.12f, 0.12f, 0.14f, 0.98f);

        _payTitle = NewText(box.transform, "Title", 20);
        var titleRt = _payTitle.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0, 0.62f);
        titleRt.anchorMax = new Vector2(1, 1);
        titleRt.offsetMin = new Vector2(16, 0);
        titleRt.offsetMax = new Vector2(-16, -8);

        _payStats = NewText(box.transform, "PayStats", 18);
        var statsRt = _payStats.GetComponent<RectTransform>();
        statsRt.anchorMin = new Vector2(0, 0.48f);
        statsRt.anchorMax = new Vector2(1, 0.62f);
        statsRt.offsetMin = new Vector2(16, 0);
        statsRt.offsetMax = new Vector2(-16, 0);
        _payStats.color = new Color(0.85f, 0.9f, 1f, 1f);

        var btnRow = new GameObject("Buttons");
        btnRow.transform.SetParent(box.transform, false);
        var brt = btnRow.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0, 0);
        brt.anchorMax = new Vector2(1, 0.42f);
        brt.offsetMin = new Vector2(16, 16);
        brt.offsetMax = new Vector2(-16, -8);
        var h = btnRow.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 12f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;

        MakePayButton(btnRow.transform, "0 元", () => ApplyHouseholdPay(0));
        MakePayButton(btnRow.transform, "5 元", () => ApplyHouseholdPay(5));
        MakePayButton(btnRow.transform, "10 元", () => ApplyHouseholdPay(10));

        _payRoot.SetActive(false);
    }

    void BuildReflectionPanel()
    {
        var canvas = NewCanvas("ReflectionCanvas", 6000);
        _reflectionRoot = canvas.gameObject;

        var dim = NewPanel(canvas.transform, "Dim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        dim.GetComponent<Image>().color = new Color(0, 0, 0, 0.75f);

        var box = NewPanel(canvas.transform, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 440));
        var boxRt2 = box.GetComponent<RectTransform>();
        boxRt2.pivot = new Vector2(0.5f, 0.5f);
        boxRt2.anchoredPosition = Vector2.zero;
        box.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);

        _reflectionBody = NewText(box.transform, "Body", 22);
        var bodyRt = _reflectionBody.GetComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0, 0.18f);
        bodyRt.anchorMax = new Vector2(1, 1);
        bodyRt.offsetMin = new Vector2(24, 0);
        bodyRt.offsetMax = new Vector2(-24, -16);

        var btn = NewButton(box.transform, "再来一局", () =>
        {
            GameSession.MatchEnded = false;
            GameSession.GameplayInputLocked = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        var btnRt = btn.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0);
        btnRt.anchorMax = new Vector2(0.5f, 0);
        btnRt.pivot = new Vector2(0.5f, 0);
        btnRt.anchoredPosition = new Vector2(0, 20);
        btnRt.sizeDelta = new Vector2(220, 48);

        _reflectionRoot.SetActive(false);
    }

    Canvas NewCanvas(string name, int sort)
    {
        var go = new GameObject(name);
        go.transform.SetParent(null, false);
        go.transform.position = Vector3.zero;
        go.transform.localScale = Vector3.one;
        go.layer = 5;
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sort;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    static GameObject NewPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchored, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = anchorMin == anchorMax ? new Vector2(0.5f, 0.5f) : anchorMin;
        rt.anchoredPosition = anchored;
        rt.sizeDelta = size;
        go.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f, 0.92f);
        return go;
    }

    Text NewText(Transform parent, string name, int fontSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400, 40);
        var t = go.AddComponent<Text>();
        t.font = _font;
        t.fontSize = fontSize;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = "";
        var le = go.AddComponent<LayoutElement>();
        le.minWidth = 200f;
        le.preferredWidth = 360f;
        le.flexibleWidth = 0f;
        return t;
    }

    Text NewHudRowText(Transform parent, string name, int fontSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>().sizeDelta = new Vector2(300, 40);
        var t = go.AddComponent<Text>();
        t.font = _font;
        t.fontSize = fontSize;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = "";
        var le = go.AddComponent<LayoutElement>();
        le.minWidth = 140f;
        le.preferredWidth = 300f;
        le.flexibleWidth = 0f;
        return t;
    }

    void MakePayButton(Transform parent, string label, Action onClick)
    {
        var go = NewButton(parent, label, onClick);
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = 44f;
        le.flexibleWidth = 1f;
    }

    GameObject NewButton(Transform parent, string label, Action onClick)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = new Color(0.25f, 0.45f, 0.75f, 1f);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() => onClick());

        var txtGo = new GameObject("Text");
        txtGo.transform.SetParent(go.transform, false);
        var trt = txtGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        var t = txtGo.AddComponent<Text>();
        t.font = _font;
        t.fontSize = 20;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = label;
        return go;
    }
}

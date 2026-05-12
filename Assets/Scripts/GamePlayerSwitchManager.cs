using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Управляет очередью хода: каждый персонаж управляется ограниченное время, затем переключение на другого.
/// </summary>
[DefaultExecutionOrder(-400)]
public class GamePlayerSwitchManager : MonoBehaviour
{
    public static GamePlayerSwitchManager Instance { get; private set; }

    [Header("Тайминг")]
    [Tooltip("Сколько секунд подряд игрок управляет одним персонажем до автосмены.")]
    public float turnDurationSeconds = 60f;

    [Tooltip("Общая длительность партии в секундах (по ТЗ — 3 минуты).")]
    public float matchDurationSeconds = 180f;

    [Header("Ссылки (пусто = авто-поиск PlayerMovement в сцене)")]
    public PlayerMovement[] players;

    [SerializeField] bool autoDiscoverPlayers = true;

    [Header("第二角色出生点（办公区）")]
    [Tooltip("勾选后：第二人始终出现在「固定世界坐标」，不受 bangongqu 移动影响。")]
    public bool lockSecondPlayerToFixedWorldPosition = true;

    [Tooltip("办公区锁定世界坐标（与 bangongqu 无关时仍生效）")]
    public Vector3 secondPlayerFixedWorldPosition = new Vector3(89.9f, 2.52f, -4.01f);

    [Tooltip("在固定坐标基础上再加一层偏移")]
    public Vector3 secondPlayerSpawnWorldOffset;

    [Tooltip("可选：拖 bangongqu。仅当上面「锁定」关闭时，用该物体世界坐标作为出生点。")]
    public Transform secondPlayerOfficeSpawnMarker;

    [Tooltip("按 Hierarchy 精确匹配第二人（推荐 Player (1)），避免排序/多角色搞错。")]
    public string secondPlayerHierarchyName = "Player (1)";

    [Tooltip("先脱离 ---Interactive--- 再设世界坐标，否则会叠父级位移，看起来像在厨房。")]
    public bool detachSecondPlayerFromParent = true;

    [Tooltip("开局多帧反复拉回坐标，防止别的脚本覆盖")]
    public int secondPlayerSpawnRepeatCount = 12;

    public float secondPlayerSpawnRepeatInterval = 0.08f;

    [Tooltip("开局前若干帧在 LateUpdate 再钉坐标，防止别的脚本在 Start 之后把人挪回厨房")]
    public int secondPlayerLateFramePinCount = 48;

    [Header("办公区银行（轮到办公角色时）")]
    [Tooltip("视为办公区回合的 players 下标（默认 1 = 第二人，与厨房第一人轮换）。")]
    public int officeBankPlayerIndex = 1;

    [Tooltip("轮到办公角色时每按一次空格，入账到 GameSession.BankBalance 的金额")]
    public float officeSpaceBankEarn = 10f;

    int _latePinFramesLeft;

    public int ActivePlayerIndex { get; private set; }
    public float TurnTimeRemaining { get; private set; }
    public float MatchTimeRemaining { get; private set; }
    public int TurnNumber { get; private set; }
    public bool IsMatchEnded { get; private set; }

    public event Action<PlayerMovement, int> OnActivePlayerChanged;
    public event Action OnMatchEnded;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ResolvePlayers();
        ActivePlayerIndex = 0;
        TurnTimeRemaining = turnDurationSeconds;
        MatchTimeRemaining = matchDurationSeconds;
        TurnNumber = 1;
        IsMatchEnded = false;
        GameSession.MatchEnded = false;
        GameSession.GameplayInputLocked = false;
        GameSession.BankBalance = GameSession.InitialBankBalance;

        _latePinFramesLeft = secondPlayerLateFramePinCount;
        ApplySecondPlayerOfficeSpawn();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        ResolvePlayers();
        BroadcastActive();
        ApplySecondPlayerOfficeSpawn();
        StartCoroutine(ReapplySecondPlayerOfficeSpawn());
    }

    IEnumerator ReapplySecondPlayerOfficeSpawn()
    {
        for (var i = 0; i < secondPlayerSpawnRepeatCount; i++)
        {
            ApplySecondPlayerOfficeSpawn();
            yield return new WaitForSeconds(secondPlayerSpawnRepeatInterval);
        }
    }

    /// <summary>
    /// 将第二角色放到办公区：优先固定世界坐标，否则用 bangongqu。
    /// </summary>
    public void ApplySecondPlayerOfficeSpawn()
    {
        if (players == null || players.Length == 0)
            return;

        var pm = ResolveSecondPlayerMovement();
        if (pm == null)
            return;

        Vector3 target;
        if (lockSecondPlayerToFixedWorldPosition)
            target = secondPlayerFixedWorldPosition + secondPlayerSpawnWorldOffset;
        else if (secondPlayerOfficeSpawnMarker != null)
            target = secondPlayerOfficeSpawnMarker.position + secondPlayerSpawnWorldOffset;
        else
            return;

        var go = pm.gameObject;

        var cc = go.GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = false;

        if (detachSecondPlayerFromParent && go.transform.parent != null)
            go.transform.SetParent(null, true);

        go.transform.SetPositionAndRotation(target, go.transform.rotation);
        Physics.SyncTransforms();

        if (cc != null)
            cc.enabled = true;

        Debug.Log($"[GamePlayerSwitchManager] 第二角色「{go.name}」→ 世界坐标 {target}（锁定固定点={lockSecondPlayerToFixedWorldPosition}）");
    }

    PlayerMovement ResolveSecondPlayerMovement()
    {
        if (!string.IsNullOrEmpty(secondPlayerHierarchyName))
        {
            var want = secondPlayerHierarchyName.Trim();
            foreach (var p in players)
            {
                if (p == null)
                    continue;
                var n = p.gameObject.name;
                if (n == want || n.StartsWith(want + "(", StringComparison.Ordinal))
                    return p;
            }
        }

        return players.Length >= 2 ? players[1] : null;
    }

    void LateUpdate()
    {
        if (_latePinFramesLeft <= 0 || !lockSecondPlayerToFixedWorldPosition)
            return;
        _latePinFramesLeft--;
        ApplySecondPlayerOfficeSpawn();
    }

    void Update()
    {
        if (players == null || players.Length == 0)
            return;

        if (!IsMatchEnded && !GameSession.GameplayInputLocked)
        {
            MatchTimeRemaining -= Time.deltaTime;
            if (MatchTimeRemaining <= 0f)
            {
                MatchTimeRemaining = 0f;
                IsMatchEnded = true;
                GameSession.MatchEnded = true;
                OnMatchEnded?.Invoke();
                return;
            }

            TurnTimeRemaining -= Time.deltaTime;
            if (TurnTimeRemaining <= 0f)
            {
                ActivePlayerIndex = (ActivePlayerIndex + 1) % players.Length;
                TurnTimeRemaining = turnDurationSeconds;
                TurnNumber++;
                BroadcastActive();
            }
        }

        if (!IsMatchEnded && !GameSession.GameplayInputLocked
            && officeBankPlayerIndex >= 0
            && ActivePlayerIndex == officeBankPlayerIndex
            && officeSpaceBankEarn > 0f
            && GameInputCompat.SpaceDown())
        {
            GameSession.BankBalance += officeSpaceBankEarn;
            GameRuntimeHudAndReflection.Instance?.RecordWorkIncome(officeSpaceBankEarn);
        }
    }

    void ResolvePlayers()
    {
        if (!autoDiscoverPlayers && players != null && players.Length > 0)
            return;

        var found = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        if (found.Length == 0)
        {
            players = Array.Empty<PlayerMovement>();
            Debug.LogWarning("[GamePlayerSwitchManager] В сцене не найдено ни одного PlayerMovement.");
            return;
        }

        Array.Sort(found, (a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
        players = found;
        for (var i = 0; i < players.Length; i++)
        {
            if (players[i] != null)
                players[i].playerID = i;
        }
    }

    void BroadcastActive()
    {
        var active = ActivePlayer;
        if (active != null)
            OnActivePlayerChanged?.Invoke(active, ActivePlayerIndex);
    }

    public PlayerMovement ActivePlayer
    {
        get
        {
            if (players == null || players.Length == 0)
                return null;
            var i = Mathf.Clamp(ActivePlayerIndex, 0, players.Length - 1);
            return players[i];
        }
    }

    public bool IsControlling(PlayerMovement movement)
    {
        if (movement == null)
            return false;
        return ActivePlayer == movement;
    }
}

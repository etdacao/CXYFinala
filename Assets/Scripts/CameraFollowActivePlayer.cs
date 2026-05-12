using UnityEngine;

/// <summary>
/// Плавно перемещает камеру к активному персонажу из GamePlayerSwitchManager.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollowActivePlayer : MonoBehaviour
{
    [Tooltip("Высота камеры над персонажем.")]
    public float heightOffset = 12f;

    [Tooltip("Смещение по Z в мировых координатах (отрицательное — «сзади»).")]
    public float backOffset = -10f;

    [Tooltip("Смещение по X.")]
    public float sideOffset = 0f;

    [Tooltip("Точка взгляда над ногами персонажа.")]
    public float lookAtHeight = 1.2f;

    public float smoothSpeed = 5f;

    Vector3 _velocity;
    bool _snapOnceToActive;
    bool _hookedEvents;

    void Awake()
    {
        TryHookManager();
    }

    void OnDestroy()
    {
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr != null && _hookedEvents)
            mgr.OnActivePlayerChanged -= OnActivePlayerChanged;
    }

    void TryHookManager()
    {
        if (_hookedEvents)
            return;
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr == null)
            return;
        mgr.OnActivePlayerChanged += OnActivePlayerChanged;
        _hookedEvents = true;
        _snapOnceToActive = true;
    }

    void OnActivePlayerChanged(PlayerMovement _, int __)
    {
        _velocity = Vector3.zero;
        _snapOnceToActive = true;
    }

    void LateUpdate()
    {
        TryHookManager();
        var mgr = GamePlayerSwitchManager.Instance;
        var target = mgr != null ? mgr.ActivePlayer : null;
        if (target == null)
            return;

        var focus = target.transform.position + Vector3.up * lookAtHeight;
        var desiredPos = target.transform.position + new Vector3(sideOffset, heightOffset, backOffset);
        if (_snapOnceToActive)
        {
            transform.position = desiredPos;
            transform.LookAt(focus);
            _snapOnceToActive = false;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, 1f / smoothSpeed);
        transform.LookAt(focus);
    }
}

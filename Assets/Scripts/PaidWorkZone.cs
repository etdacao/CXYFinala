using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 办公区范围：仅用于判定「是否在做家务」（IsPlayerInOfficeWorkZone）。
/// 银行加钱由 GamePlayerSwitchManager 在轮到办公角色时按空格处理，不依赖本碰撞体。
/// </summary>
[RequireComponent(typeof(Collider))]
public class PaidWorkZone : MonoBehaviour
{
    static readonly List<PaidWorkZone> s_Instances = new();

    Collider _col;

    [Tooltip("扩大判定范围（米），避免贴地时 bounds 边界漏检")]
    public float boundsPadding = 0.5f;

    public static bool IsPlayerInOfficeWorkZone(PlayerMovement pm)
    {
        if (pm == null)
            return false;
        foreach (var z in s_Instances)
        {
            if (z == null || !z.isActiveAndEnabled)
                continue;
            if (z.ContainsPlayerCapsule(pm))
                return true;
        }

        return false;
    }

    void Awake()
    {
        _col = GetComponent<Collider>();
        if (_col != null && !_col.isTrigger)
            Debug.LogWarning($"[PaidWorkZone] {name} 的 Collider 建议勾选 Is Trigger，避免挡路。", this);
    }

    void OnEnable() => s_Instances.Add(this);

    void OnDisable() => s_Instances.Remove(this);

    bool ContainsWorldPosition(Vector3 worldPos)
    {
        if (_col == null)
            return false;
        var b = _col.bounds;
        if (boundsPadding > 0f)
            b.Expand(boundsPadding);
        var low = worldPos + Vector3.up * 0.05f;
        var mid = worldPos + Vector3.up * 1f;
        var high = worldPos + Vector3.up * 1.65f;
        return b.Contains(low) || b.Contains(mid) || b.Contains(high);
    }

    bool ContainsPlayerCapsule(PlayerMovement pm)
    {
        if (pm == null)
            return false;
        var root = pm.transform.position;
        if (ContainsWorldPosition(root))
            return true;

        var cc = pm.GetComponent<CharacterController>();
        if (cc == null)
            return ContainsWorldPosition(root + Vector3.up * 1.2f);

        var worldCenter = cc.transform.TransformPoint(cc.center);
        var half = Mathf.Max(0.1f, cc.height * 0.5f);
        const float step = 0.35f;
        for (var y = -half; y <= half; y += step)
        {
            if (ContainsWorldPosition(worldCenter + Vector3.up * y))
                return true;
        }

        return false;
    }
}

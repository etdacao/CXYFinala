using System.Collections;
using UnityEngine;

/// <summary>
/// 把指定角色放到「出生标记」的世界坐标。
/// 重要：若开启「向下射线贴地」，会把人放到射线碰到的第一个地面，标记点的 Y 会被忽略——
/// 你把 bangongqu 抬高，人仍会出现在楼下/地面上，看起来像没跟着标记走。
/// 需要角色精确出现在空物体位置时，请关闭贴地，并把本脚本挂在 bangongqu 上勾选「用本物体当标记」。
/// </summary>
public class PlayerSpawnByMarker : MonoBehaviour
{
    [Tooltip("勾选：出生点 = 本脚本所在物体的 Transform（推荐把脚本挂在 bangongqu 上，不用拖引用）")]
    public bool useThisGameObjectAsMarker;

    [Tooltip("未勾选上一项时可用：直接拖场景里的 bangongqu")]
    public Transform markerOverride;

    [Tooltip("未拖引用且未挂在本物体上时，按名字查找（重名时可能找错）")]
    public string markerObjectName = "bangongqu";

    [Tooltip("要移动的角色 Hierarchy 名字")]
    public string playerObjectName = "Player (1)";

    public Vector3 positionOffset = Vector3.zero;

    [Tooltip("关闭：角色精确出现在标记的世界坐标（含高度）。开启：从标记上方射线找地面，标记的 Y 基本会被忽略。")]
    public bool snapToGroundBelowMarker;

    public float groundProbeRaise = 25f;
    public float groundProbeDistance = 80f;
    public float groundClearance = 0.1f;
    public LayerMask groundLayers = ~0;

    public bool logWarningIfMissing = true;

    [Tooltip("多等几帧再传送，避免预制体/父节点覆盖坐标")]
    public int extraFramesBeforeSpawn = 2;

    void Start()
    {
        StartCoroutine(SpawnDelayed());
    }

    IEnumerator SpawnDelayed()
    {
        for (var i = 0; i < extraFramesBeforeSpawn; i++)
            yield return null;

        ApplySpawn();
        yield return null;
        ApplySpawn();
        yield return new WaitForSeconds(0.05f);
        ApplySpawn();
    }

    [ContextMenu("Apply Spawn Now")]
    public void ApplySpawn()
    {
        if (string.IsNullOrEmpty(playerObjectName))
            return;

        Transform markerT = null;
        if (useThisGameObjectAsMarker)
            markerT = transform;
        else if (markerOverride != null)
            markerT = markerOverride;
        else if (!string.IsNullOrEmpty(markerObjectName))
        {
            var mgo = GameObject.Find(markerObjectName);
            if (mgo != null)
                markerT = mgo.transform;
        }

        if (markerT == null)
        {
            if (logWarningIfMissing)
                Debug.LogWarning($"[PlayerSpawnByMarker] 没有可用标记物体。");
            return;
        }

        var go = GameObject.Find(playerObjectName);
        if (go == null)
        {
            if (logWarningIfMissing)
                Debug.LogWarning($"[PlayerSpawnByMarker] 未找到「{playerObjectName}」。");
            return;
        }

        var target = markerT.position + positionOffset;

        if (snapToGroundBelowMarker)
        {
            var origin = target + Vector3.up * groundProbeRaise;
            if (Physics.Raycast(origin, Vector3.down, out var hit, groundProbeRaise + groundProbeDistance, groundLayers,
                    QueryTriggerInteraction.Ignore))
                target = hit.point + Vector3.up * groundClearance;
            else if (logWarningIfMissing)
                Debug.LogWarning($"[PlayerSpawnByMarker] 未打到地面，改用标记原始坐标 {target}");
        }

        var cc = go.GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = false;

        go.transform.SetPositionAndRotation(target, go.transform.rotation);
        Physics.SyncTransforms();

        if (cc != null)
            cc.enabled = true;

        Debug.Log($"[PlayerSpawnByMarker] 「{playerObjectName}」→ 世界坐标 {target}（标记「{markerT.name}」@{markerT.position}，贴地={snapToGroundBelowMarker}）");
    }
}

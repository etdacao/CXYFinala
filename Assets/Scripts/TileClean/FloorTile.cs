using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FloorTile : MonoBehaviour
{
    [Header("Materials")]
    public Renderer tileRenderer;
    public Material dirtyMaterial;
    public Material cleanMaterial;

    [Header("Particles")]
    public GameObject dirtyParticles;
    public GameObject cleanParticles;

    [Header("Cleaning Settings")]
    [Tooltip("在脏砖上按一次空格即完成清洁（脏粒子立刻关掉）。若改回 false 则恢复为长按 holdTimeToClean 秒。")]
    public bool cleanOnSingleSpacePress = true;

    [Tooltip("cleanOnSingleSpacePress 为 false 时，需按住空格累计该秒数才变干净。")]
    public float holdTimeToClean = 2f;

    public float dirtyAgainTime = 5f;



    private readonly HashSet<PlayerMovement> playersOnTile = new();
    private bool isClean = false;
    private float holdTimer = 0f;

    void Start()
    {
        SetDirtyState();
    }

    void Update()
    {
        if (GameSession.MatchEnded || GameSession.GameplayInputLocked)
            return;

        var mgrChore = GamePlayerSwitchManager.Instance;
        var activeChore = mgrChore != null ? mgrChore.ActivePlayer : null;
        if (activeChore != null && PaidWorkZone.IsPlayerInOfficeWorkZone(activeChore))
            return;

        if (!isClean && CanActivePlayerCleanHere())
        {
            if (cleanOnSingleSpacePress)
            {
                if (GameInputCompat.SpaceDown())
                {
                    SetCleanState();
                    StartCoroutine(BeDirtyAgainAfterDelay());
                }
            }
            else
            {
                if (GameInputCompat.SpaceHeld())
                {
                    holdTimer += Time.deltaTime;
                    if (holdTimer >= holdTimeToClean)
                    {
                        SetCleanState();
                        StartCoroutine(BeDirtyAgainAfterDelay());
                    }
                }
                else
                    holdTimer = 0f;
            }
        }
    }
    

/// <summary>
/// custom function
/// </summary>
    //把地面设置成脏的，一次性
    void SetDirtyState()
    {
        isClean = false;
        holdTimer = 0f;

        if (tileRenderer != null && dirtyMaterial != null)
            tileRenderer.material = dirtyMaterial;

        if (dirtyParticles != null)
            dirtyParticles.SetActive(true);

        if (cleanParticles != null)
            cleanParticles.SetActive(false);
    }

    void SetCleanState()
    {
        isClean = true;
        holdTimer = 0f;

        if (tileRenderer != null && cleanMaterial != null)
            tileRenderer.material = cleanMaterial;

        if (dirtyParticles != null)
            dirtyParticles.SetActive(false);

        if (cleanParticles != null)
            cleanParticles.SetActive(true);

        Debug.Log(gameObject.name + "is cleaned!");
        var who = GamePlayerSwitchManager.Instance != null
            ? GamePlayerSwitchManager.Instance.ActivePlayer
            : null;
        GameRuntimeHudAndReflection.Instance?.NotifyHouseholdChoreCompleted(who);
    }

    IEnumerator BeDirtyAgainAfterDelay()
    {
        yield return new WaitForSeconds(dirtyAgainTime);
        SetDirtyState();
        Debug.Log(gameObject.name + "is dirty again!");
    }

    bool CanActivePlayerCleanHere()
    {
        if (playersOnTile.Count == 0)
            return false;
        var mgr = GamePlayerSwitchManager.Instance;
        if (mgr == null || mgr.ActivePlayer == null)
            return true;
        return playersOnTile.Contains(mgr.ActivePlayer);
    }

    private void OnTriggerEnter(Collider other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            playersOnTile.Add(pm);
            Debug.Log("Player is on the" + gameObject.name);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null && playersOnTile.Remove(pm))
            holdTimer = 0f;
    }
}
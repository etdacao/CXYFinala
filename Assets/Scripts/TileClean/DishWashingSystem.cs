using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DishWashingSystem : MonoBehaviour
{
    public List<GameObject> dirtyPlates = new List<GameObject>();

    public float spawnInterval = 5f;
    private readonly HashSet<PlayerMovement> playersInRange = new();

    void Start()
    {
        StartCoroutine(SpawnPlates());
    }

    void Update()
    {
        if (GameSession.MatchEnded || GameSession.GameplayInputLocked)
            return;

        var mgr = GamePlayerSwitchManager.Instance;
        var active = mgr != null ? mgr.ActivePlayer : null;
        if (active != null && PaidWorkZone.IsPlayerInOfficeWorkZone(active))
            return;

        if (playersInRange.Count == 0 || !GameInputCompat.SpaceDown())
            return;

        if (mgr != null && active != null && !playersInRange.Contains(active))
            return;

        WashPlate();
    }

    void WashPlate()
    {
        if (dirtyPlates.Count > 0)
        {
            GameObject plate = dirtyPlates[dirtyPlates.Count - 1];
            dirtyPlates.RemoveAt(dirtyPlates.Count - 1);
            Destroy(plate);

            Debug.Log("Washed one plate.");
        }
    }

    IEnumerator SpawnPlates()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            Debug.Log("Spawn plate tick.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            playersInRange.Add(pm);
            Debug.Log("进入洗碗区");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            playersInRange.Remove(pm);
            Debug.Log("离开洗碗区");
        }
    }
}

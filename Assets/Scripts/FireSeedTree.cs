using UnityEngine;
using System.Collections;

public class FireSeedTree : MonoBehaviour
{
    [Header("Seed Spawn Settings")]
    public GameObject fireSeedPrefab;     // The collectable seed prefab
    public Transform[] spawnPoints;       // Where seeds appear
    public float respawnDelay = 180f;     // Time in seconds before regrowing (3 minutes)

    private bool isRespawning = false;
    public bool isTaken = false;

    private void Start()
    {
        SpawnAllSeeds();
    }

    private void Update()
    {
        if (isTaken)
        {
            StartCoroutine(CheckAfterDelay());
            isTaken = false;
        }
    }
    public void SpawnAllSeeds()
    {
        foreach (Transform point in spawnPoints)
        {
            if (point.childCount == 0) // Only spawn if none exists
            {
                GameObject newSeed = Instantiate(fireSeedPrefab, point.position, Quaternion.identity, point);
            }
        }
    }

    public IEnumerator CheckAfterDelay()
    {
        yield return null; // wait 1 frame
        CheckIfEmpty();
    }

    private void CheckIfEmpty()
    {
        bool allGone = true;

        foreach (Transform point in spawnPoints)
        {
            if (point.childCount > 0)
            {
                allGone = false;
                break;
            }
        }

        if (allGone && !isRespawning)
        {
            StartCoroutine(RespawnSeedsAfterDelay());
        }
    }

    private IEnumerator RespawnSeedsAfterDelay()
    {
        isRespawning = true;
        Debug.Log($"🌱 Seeds collected — will respawn in {respawnDelay} seconds...");
        yield return new WaitForSeconds(respawnDelay);
        SpawnAllSeeds();
        isRespawning = false;
        Debug.Log("🔥 Fire seeds have regrown!");
    }
}

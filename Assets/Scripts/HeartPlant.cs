using UnityEngine;
using System.Collections;

public class HeartPlant : MonoBehaviour
{
    [Header("Heart Spawn Settings")]
    public GameObject HeartPrefab;     // The collectable seed prefab
    public Transform[] spawnPoints;       // Where seeds appear
    public float respawnDelay = 10f;     

    private bool isRespawning = false;
    public bool isTaken = false;

    private void Start()
    {
        SpawnAllHearts();
    }

    private void Update()
    {
        if (isTaken)
        {
            StartCoroutine(CheckAfterDelay());
            isTaken = false;
        }
    }
    public void SpawnAllHearts()
    {
        foreach (Transform point in spawnPoints)
        {
            if (point.childCount == 0) // Only spawn if none exists
            {
                GameObject newSeed = Instantiate(HeartPrefab, point.position, Quaternion.identity, point);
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
        Debug.Log($"🌱 Hearts collected — will respawn in {respawnDelay} seconds...");
        yield return new WaitForSeconds(respawnDelay);
        SpawnAllHearts();
        isRespawning = false;
        Debug.Log("🔥 Hearts have regrown!");
    }
}

using UnityEngine;
using System.Collections;

/// <summary>
/// Manages fire seed spawn points on a tree.
/// Handles seed collection, respawn timing, and tracking if seeds are taken.
/// </summary>
public class FireSeedTree : MonoBehaviour
{
    [Header("Seed Spawn Settings")]
    public GameObject fireSeedPrefab;     // Prefab of the collectible Fire Seed
    public Transform[] spawnPoints;       // Positions where seeds can spawn
    public float respawnDelay = 180f;     // Time in seconds before seeds respawn (default: 3 minutes)

    [Header("State Tracking")]
    private bool isRespawning = false;    // Tracks if the tree is currently waiting to respawn seeds
    public bool isTaken = false;          // Flag set by FireSeedPickup when a seed is collected

    /// <summary>
    /// On start, spawn seeds at all spawn points.
    /// </summary>
    private void Start()
    {
        SpawnAllSeeds();
    }

    /// <summary>
    /// Checks each frame if a seed has been taken, and triggers a respawn check.
    /// </summary>
    private void Update()
    {
        if (isTaken)
        {
            // Start a delayed check (next frame) to determine if all seeds are gone
            StartCoroutine(CheckAfterDelay());
            isTaken = false;
        }
    }

    /// <summary>
    /// Spawns seeds at all spawn points if none exist at that point.
    /// </summary>
    public void SpawnAllSeeds()
    {
        foreach (Transform point in spawnPoints)
        {
            if (point.childCount == 0) // Only spawn if no seed is present
            {
                Instantiate(fireSeedPrefab, point.position, Quaternion.identity, point);
            }
        }
    }

    /// <summary>
    /// Waits one frame before checking if the tree is empty.
    /// </summary>
    private IEnumerator CheckAfterDelay()
    {
        yield return null; // Wait one frame
        CheckIfEmpty();
    }

    /// <summary>
    /// Checks if all spawn points are empty.
    /// If so, starts the respawn coroutine.
    /// </summary>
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

    /// <summary>
    /// Waits for the respawn delay, then respawns all seeds.
    /// </summary>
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

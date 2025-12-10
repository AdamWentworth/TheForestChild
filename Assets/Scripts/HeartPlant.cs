using UnityEngine;
using System.Collections;

/// <summary>
/// Spawns and respawns heart pickups for the player.
/// Notifies when hearts are collected and manages respawn timing.
/// </summary>
public class HeartPlant : MonoBehaviour
{
    #region Spawn Settings
    [Header("Heart Spawn Settings")]
    public GameObject heartPrefab;      // The collectable heart prefab
    public Transform[] spawnPoints;     // Locations where hearts appear
    public float respawnDelay = 10f;    // Time before hearts respawn
    #endregion

    #region State
    private bool isRespawning = false;  // Prevent multiple respawns at the same time
    public bool isTaken = false;        // Flag set when a heart is collected
    #endregion

    #region Unity Callbacks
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
    #endregion

    #region Heart Management
    /// <summary>
    /// Spawns a heart prefab at each empty spawn point.
    /// </summary>
    public void SpawnAllHearts()
    {
        foreach (Transform point in spawnPoints)
        {
            if (point.childCount == 0)
            {
                Instantiate(heartPrefab, point.position, Quaternion.identity, point);
            }
        }
    }

    /// <summary>
    /// Waits a frame before checking if all hearts are gone.
    /// </summary>
    public IEnumerator CheckAfterDelay()
    {
        yield return null;
        CheckIfEmpty();
    }

    /// <summary>
    /// Checks if all spawn points are empty, and triggers respawn if needed.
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
            StartCoroutine(RespawnHeartsAfterDelay());
        }
    }

    /// <summary>
    /// Waits for respawnDelay seconds before spawning hearts again.
    /// </summary>
    private IEnumerator RespawnHeartsAfterDelay()
    {
        isRespawning = true;
        Debug.Log($"🌱 Hearts collected — will respawn in {respawnDelay} seconds...");
        yield return new WaitForSeconds(respawnDelay);
        SpawnAllHearts();
        isRespawning = false;
        Debug.Log("🔥 Hearts have regrown!");
    }
    #endregion
}

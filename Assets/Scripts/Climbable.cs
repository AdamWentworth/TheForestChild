using UnityEngine;

/// <summary>
/// Represents a climbable object (e.g., a stalk or vine).
/// Provides utility functions for climbing mechanics.
/// </summary>
public class Climbable : MonoBehaviour
{
    /// <summary>
    /// Returns the closest point on the stalk for a given position.
    /// Keeps the player centered on the stalk’s XZ plane while maintaining the original Y (height).
    /// </summary>
    public Vector3 GetClosestPointOnStalk(Vector3 position)
    {
        // Keeps player centered on stalk’s XZ position
        return new Vector3(transform.position.x, position.y, transform.position.z);
    }
}

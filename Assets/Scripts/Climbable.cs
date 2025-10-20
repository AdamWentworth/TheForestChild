using UnityEngine;

public class Climbable : MonoBehaviour
{
    public Vector3 GetClosestPointOnStalk(Vector3 position)
    {
        // Keeps player centered on stalk’s XZ position
        return new Vector3(transform.position.x, position.y, transform.position.z);
    }
}

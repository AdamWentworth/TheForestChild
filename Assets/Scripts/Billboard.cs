using UnityEngine;

/// <summary>
/// Keeps this object facing the camera at all times (UI billboarding).
/// </summary>
public class Billboard : MonoBehaviour
{
    private Transform cam;

    void Start() => cam = Camera.main.transform;

    void LateUpdate()
    {
        transform.LookAt(transform.position + cam.forward);
    }
}


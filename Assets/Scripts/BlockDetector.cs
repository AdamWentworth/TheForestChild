// BlockDetector.cs
//
// Detects nearby blocks using a trigger collider and keeps an updated list.
// Also supports manual refreshing using precise physics overlap checks,
// and draws the detection shape in the editor for debugging.

using System;
using System.Collections.Generic;
using UnityEngine;

public class BlockDetector : MonoBehaviour
{
    [SerializeField] private string targetTag = "Block"; // Only detect objects with this tag

    // HashSet prevents duplicates and allows fast add/remove operations
    private readonly HashSet<GameObject> nearbyBlocks = new HashSet<GameObject>();

    private Collider col; // Cached reference to the detector's trigger collider

    private void Awake()
    {
        col = GetComponent<Collider>();
    }

    private void Start()
    {
        // Ensure initial overlap results are correct even if blocks start inside the trigger
        RefreshNearbyBlocks();
    }

    /// <summary>
    /// Calculates the approximate detection radius for different collider types.
    /// Used for fallback debug drawing.
    /// </summary>
    private float GetEffectiveRadius(Collider c)
    {
        if (c is SphereCollider sphere)
        {
            // Spheres use their radius directly
            return sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
        }
        else if (c is CapsuleCollider capsule)
        {
            // Capsules use radius + part of height
            float maxScale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
            return capsule.radius * maxScale + (capsule.height * 0.5f * maxScale);
        }
        else if (c is BoxCollider box)
        {
            // Boxes use half of their largest dimension as an approximate radius
            Vector3 scaledSize = Vector3.Scale(box.size, transform.lossyScale);
            return Mathf.Max(scaledSize.x, scaledSize.y, scaledSize.z) * 0.5f;
        }
        else
        {
            // Very rough fallback — magnitude of extents
            return c.bounds.extents.magnitude;
        }
    }

    /// <summary>
    /// Returns center offset for different collider types.
    /// </summary>
    private Vector3 GetColliderCenter(Collider c)
    {
        if (c is SphereCollider sphere) return sphere.center;
        if (c is CapsuleCollider capsule) return capsule.center;
        if (c is BoxCollider box) return box.center;

        // For unknown colliders, use world bounds center
        return c.bounds.center - transform.position;
    }

    public void SetTargetTag(string tag)
    {
        targetTag = tag;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only track objects with the target tag, and avoid self
        if (other.CompareTag(targetTag) && other.gameObject != gameObject)
        {
            nearbyBlocks.Add(other.gameObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Some objects may already be destroyed when exiting
        if (other == null || other.gameObject == null)
            return;

        string otherTag = other.gameObject.tag;

        if (other.CompareTag(targetTag))
        {
            nearbyBlocks.Remove(other.gameObject);
        }
    }

    /// <summary>
    /// Returns a read-only collection of currently detected objects.
    /// </summary>
    public IReadOnlyCollection<GameObject> GetNearbyBlocks()
    {
        return nearbyBlocks;
    }

    /// <summary>
    /// Rebuilds the list by performing physics overlap tests that match the trigger volume.
    /// Handles Sphere, Capsule, and Box colliders properly.
    /// </summary>
    public void RefreshNearbyBlocks()
{
    if (col == null) return;

    nearbyBlocks.Clear();

    // Sphere detector
    if (col is SphereCollider sphere)
    {
        Vector3 center = transform.TransformPoint(sphere.center);
        float radius = sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);

        Collider[] hits = Physics.OverlapSphere(center, radius);
        AddValidHits(hits);
    }
    // Capsule detector
    else if (col is CapsuleCollider capsule)
    {
        Vector3 center = transform.TransformPoint(capsule.center);
        Vector3 lossyScale = transform.lossyScale;

        // Get radius in XZ plane
        float radius = Mathf.Max(capsule.radius * lossyScale.x, capsule.radius * lossyScale.z);

        // Full height along local Y axis (excluding hemispheres)
        float halfHeight = Mathf.Max(0f, capsule.height * 0.5f - capsule.radius) * lossyScale.y;

        Vector3 p1 = center + Vector3.up * halfHeight;
        Vector3 p2 = center - Vector3.up * halfHeight;

        Collider[] hits = Physics.OverlapCapsule(p1, p2, radius);
        AddValidHits(hits);
    }
    // Box detector
    else if (col is BoxCollider box)
    {
        Vector3 center = transform.TransformPoint(box.center);
        Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, transform.lossyScale);

        // Include rotation
        Collider[] hits = Physics.OverlapBox(center, halfExtents, transform.rotation);
        AddValidHits(hits);
    }
    // Generic fallback (approximate sphere)
    else
    {
        Vector3 center = col.bounds.center;
        float radius = col.bounds.extents.magnitude;

        Collider[] hits = Physics.OverlapSphere(center, radius);
        AddValidHits(hits);
    }
}

/// <summary>
/// Filters overlap results and adds valid tagged targets.
/// </summary>
private void AddValidHits(Collider[] hits)
{
    foreach (var hit in hits)
    {
        if (hit != null && hit.gameObject != gameObject && hit.CompareTag(targetTag))
        {
            nearbyBlocks.Add(hit.gameObject);
        }
    }
}

    /// <summary>
    /// Apply an action to every detected nearby block.
    /// Useful for: pushing updates, toggling, scanning, etc.
    /// </summary>
    public void ForEachNearbyBlock(Action<GameObject> action)
    {
        //Debug.Log("Block Detector: Checking...");
        foreach (GameObject block in nearbyBlocks)
        {
            if (block != null)
            {
                //Debug.Log("Performing action");
                action(block);
            }
        }
    }

    /// <summary>
    /// Draws a visualization of the detection volume when selected in the editor.
    /// Helps debug detection range in Scene View.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (col == null) return;

        Gizmos.color = Color.cyan;

        if (col is SphereCollider sphere)
        {
            Vector3 center = transform.TransformPoint(sphere.center);
            float radius = sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
            Gizmos.DrawWireSphere(center, radius);
        }
        else if (col is CapsuleCollider capsule)
        {
            Vector3 center = transform.TransformPoint(capsule.center);
            Vector3 lossyScale = transform.lossyScale;

            // Full radius in XZ plane
            float radiusX = capsule.radius * lossyScale.x;
            float radiusZ = capsule.radius * lossyScale.z;
            float halfHeight = Mathf.Max(0f, capsule.height * 0.5f - capsule.radius) * lossyScale.y;

            Vector3 top = center + Vector3.up * halfHeight;
            Vector3 bottom = center - Vector3.up * halfHeight;

            // Draw hemispherical ends
            Gizmos.DrawWireSphere(top, Mathf.Max(radiusX, radiusZ));
            Gizmos.DrawWireSphere(bottom, Mathf.Max(radiusX, radiusZ));

            // Draw vertical edges
            Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            foreach (var dir in directions)
            {
                Vector3 edge = new Vector3(dir.x * radiusX, 0, dir.z * radiusZ);
                Gizmos.DrawLine(top + edge, bottom + edge);
            }

            // Draw intermediate horizontal ellipses along cylinder
            int segments = 8;
            for (int i = 1; i < segments; i++)
            {
                float t = i / (float)segments;
                Vector3 level = Vector3.Lerp(bottom, top, t);
                DrawWireEllipse(level, radiusX, radiusZ);
            }
        }
        else if (col is BoxCollider box)
        {
            Vector3 center = transform.TransformPoint(box.center);
            Vector3 size = Vector3.Scale(box.size, transform.lossyScale);
            Gizmos.matrix = Matrix4x4.TRS(center, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.matrix = Matrix4x4.identity;
        }
        else
        {
            // fallback for generic colliders
            Gizmos.DrawWireSphere(col.bounds.center, col.bounds.extents.magnitude);
        }
    }

    /// <summary>
    /// Helper to draw an ellipse on the XZ plane.
    /// Used for debugging capsule shapes.
    /// </summary>
    private void DrawWireEllipse(Vector3 center, float radiusX, float radiusZ)
    {
        int segments = 16;
        Vector3 prevPoint = center + new Vector3(radiusX, 0, 0);
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2 / segments;
            Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * radiusX, 0, Mathf.Sin(angle) * radiusZ);
            Gizmos.DrawLine(prevPoint, nextPoint);
            prevPoint = nextPoint;
        }
    }
}

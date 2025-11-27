// BlockDetector.cs

using System;
using System.Collections.Generic;
using UnityEngine;

public class BlockDetector : MonoBehaviour
{
    [SerializeField] private string targetTag = "Block";

    private readonly HashSet<GameObject> nearbyBlocks = new HashSet<GameObject>();

    private Collider col;

    private void Awake()
    {
        col = GetComponent<Collider>();

        //if (col == null)
        //{
        //    Debug.LogWarning($"{gameObject.name} has no Collider attached!");
        //}
        //else
        //{
        //    Debug.Log($"{gameObject.name} has a {col.GetType().Name} attached. IsTrigger={col.isTrigger}");
        //}

        //col.isTrigger = true;
    }

    private void Start()
    {
        RefreshNearbyBlocks();
    }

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
            // Fallback for any other collider type
            return c.bounds.extents.magnitude;
        }
    }

    private Vector3 GetColliderCenter(Collider c)
    {
        if (c is SphereCollider sphere) return sphere.center;
        if (c is CapsuleCollider capsule) return capsule.center;
        if (c is BoxCollider box) return box.center;
        return c.bounds.center - transform.position;
    }

    public void SetTargetTag(string tag)
    {
        targetTag = tag;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag) && other.gameObject != gameObject)
        {
            nearbyBlocks.Add(other.gameObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        //Debug.Log(other.gameObject);
        if (other == null || other.gameObject == null)
            return;

        string otherTag = other.gameObject.tag;

        if (other.CompareTag(targetTag))
        {
            nearbyBlocks.Remove(other.gameObject);
        }
    }

    public IReadOnlyCollection<GameObject> GetNearbyBlocks()
    {
        return nearbyBlocks;
    }

    public void RefreshNearbyBlocks()
{
    if (col == null) return;

    nearbyBlocks.Clear();

    if (col is SphereCollider sphere)
    {
        Vector3 center = transform.TransformPoint(sphere.center);
        float radius = sphere.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);

        Collider[] hits = Physics.OverlapSphere(center, radius);
        AddValidHits(hits);
    }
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
    else if (col is BoxCollider box)
    {
        Vector3 center = transform.TransformPoint(box.center);
        Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, transform.lossyScale);

        // Include rotation
        Collider[] hits = Physics.OverlapBox(center, halfExtents, transform.rotation);
        AddValidHits(hits);
    }
    else
    {
        // fallback for generic colliders
        Vector3 center = col.bounds.center;
        float radius = col.bounds.extents.magnitude;

        Collider[] hits = Physics.OverlapSphere(center, radius);
        AddValidHits(hits);
    }

    //Debug.Log($"{gameObject.name} refreshed nearby blocks. Count: {nearbyBlocks.Count}");
}

// Helper to filter valid hits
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
    /// Apply a given action to all nearby blocks.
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

    // Draw an ellipse in XZ plane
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

using System;
using System.Collections.Generic;
using UnityEngine;

public class BlockDetector : MonoBehaviour
{
    [SerializeField] private string targetTag = "Block";

    private readonly HashSet<GameObject> nearbyBlocks = new HashSet<GameObject>();

    private void Awake()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;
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

    /// <summary>
    /// Apply a given action to all nearby blocks.
    /// </summary>
    public void ForEachNearbyBlock(Action<GameObject> action)
    {
        foreach (GameObject block in nearbyBlocks)
        {
            if (block != null)
                action(block);
        }
    }

    private void OnDrawGizmosSelected()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        if (col != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position,
                col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z));
        }
    }
}

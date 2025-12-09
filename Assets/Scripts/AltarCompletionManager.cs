using UnityEngine;
using System.Collections;

public class AltarCompletionManager : MonoBehaviour
{
    [Header("Altar Snappers")]
    public BlockSnap[] altars;   // drag your altar BlockSnap components here

    [Header("Object To Remove")]
    public GameObject objectToRemove;  // the door, barrier, etc.

    [Header("Object To Move")]
    public GameObject objectToMove;

    [Header("Object To Rotate")]
    public GameObject objectToRotate;
    public float degrees = 180f;

    [Header("Object To Dry")]
    public Waterway water;

    [Header("Progress Flags")]
    [Tooltip("True if at least ONE altar currently has a snapped seed fragment.")]
    public bool hasAnySeedOnAltar = false;

    [Tooltip("True if ALL altars currently have snapped seed fragments.")]
    public bool allFilled = false;

    [SerializeField]
    private bool removed = false;

    private void Update()
    {
        if (removed) return;

        bool localAllFilled = true;
        bool localAnyFilled = false;

        // Evaluate altar state
        foreach (BlockSnap altar in altars)
        {
            if (altar == null) continue;

            if (altar.snapped)
            {
                localAnyFilled = true;
            }
            else
            {
                localAllFilled = false;
            }
        }

        hasAnySeedOnAltar = localAnyFilled;
        allFilled = localAllFilled;

        if (allFilled)
        {
            removed = true;
            RemoveObject();
            Open();
        }
    }

    private void RemoveObject()
    {
        if (objectToRemove != null)
        {
            Destroy(objectToRemove);
        }
    }

    private void Open()
    {
        if (objectToMove != null)
        {
            StartCoroutine(SlideDown(objectToMove, 1f));
        }

        if (objectToRotate != null)
        {
            StartCoroutine(RotateObject(objectToRotate, degrees, 3f));
        }

        if (water != null)
        {
            if (water.source)
            {
                water.source = false;
            }
            water.Dry();
        }
    }

    private IEnumerator SlideDown(GameObject obj, float duration = 1.5f)
    {
        Debug.Log("Sliding Down");
        if (obj == null) yield break;

        float height = obj.GetComponent<Renderer>().bounds.size.y;
        Vector3 startPos = obj.transform.position;
        Vector3 endPos = startPos - new Vector3(0, height, 0);

        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float blend = Mathf.SmoothStep(0, 1, t / duration);
            obj.transform.position = Vector3.Lerp(startPos, endPos, blend);
            yield return null;
        }

        obj.transform.position = endPos; // final clamp
    }

    private IEnumerator RotateObject(GameObject obj, float degrees, float duration = 1f)
    {
        if (obj == null) yield break;

        Quaternion startRot = obj.transform.rotation;
        Quaternion endRot = startRot * Quaternion.Euler(0f, degrees, 0f); // rotate around Y axis

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float blend = Mathf.SmoothStep(0, 1, t / duration);
            obj.transform.rotation = Quaternion.Slerp(startRot, endRot, blend);
            yield return null;
        }

        obj.transform.rotation = endRot; // final clamp
    }
}

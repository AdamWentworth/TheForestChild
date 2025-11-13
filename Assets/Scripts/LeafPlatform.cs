using UnityEngine;

public class LeafPlatform : MonoBehaviour
{
    private Waterway waterway;
    private Renderer rend;
    private BoxCollider meshCollider;

    [Header("Platform Settings")]
    public Color dryColor = new Color(0.3f, 0.8f, 0.3f, 1f);
    public Color wetColor = new Color(0.1f, 0.5f, 0.1f, 1f);

    [Header("Curl Settings")]
    public float dryZScale = 0.2f;
    public float wetZScale = 1f;
    public float scaleSpeed = 8f;


    private Vector3 targetScale;
    private Vector3 initialScale;
    private Vector3 initialLocalPos;

    void Awake()
    {
        waterway = GetComponent<Waterway>();
        rend = GetComponent<Renderer>();
        meshCollider = GetComponent<BoxCollider>();

        initialScale = transform.localScale;
        targetScale = initialScale;
        initialLocalPos = transform.localPosition; // store original pivot position
    }

    void Update()
    {
        // Update color
        rend.material.color = waterway.flooded ? wetColor : dryColor;

        // === Enable or disable collider ===
        if (meshCollider != null)
            meshCollider.enabled = waterway.flooded;

        // Target Z scale
        float zScale = waterway.flooded ? wetZScale : dryZScale;
        float targetXScale = waterway.flooded ? 1f : 0.5f; // slightly shrink X when dry

        Vector3 targetScale = new Vector3(initialScale.x * targetXScale, initialScale.y, initialScale.z * zScale);

        // Interpolate scale
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * scaleSpeed);

        // Move along Z relative to original position so leaf stays grounded
        float zOffset = (1 - zScale) * 0.5f * initialScale.z; // adjust by original scale
        Vector3 targetPosition = initialLocalPos + new Vector3(0, 0, zOffset);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime * scaleSpeed);
    }
}

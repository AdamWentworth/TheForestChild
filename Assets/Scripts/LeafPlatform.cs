using UnityEngine;

public class LeafPlatform : MonoBehaviour
{
    private Waterway waterway;
    private Renderer rend;
    private BoxCollider meshCollider;

    [Header("Platform Settings")]
    public Color dryColor = new Color(0.3f, 0.8f, 0.3f, 1f); // Color when not flooded
    public Color wetColor = new Color(0.1f, 0.5f, 0.1f, 1f); // Color when flooded

    [Header("Curl Settings")]
    public float dryZScale = 0.2f;  // How thin the leaf gets when dry (curls upward)
    public float wetZScale = 1f;    // Leaf flattens when wet (uncurls)
    public float scaleSpeed = 8f;   // Speed of scale/position transitions

    private Vector3 initialScale;
    private Vector3 initialLocalPos;

    void Awake()
    {
        waterway = GetComponent<Waterway>();
        rend = GetComponent<Renderer>();
        meshCollider = GetComponent<BoxCollider>();

        initialScale = transform.localScale;
        initialLocalPos = transform.localPosition; // Save original grounded position
    }

    void Update()
    {
        // === Update color based on water state ===
        rend.material.color = waterway.flooded ? wetColor : dryColor;

        // === Enable collider only when leaf is solid (wet) ===
        if (meshCollider != null)
            meshCollider.enabled = waterway.flooded;

        // === Determine target scale ===
        float zScale = waterway.flooded ? wetZScale : dryZScale;
        float targetXScale = waterway.flooded ? 1f : 0.5f; // slightly shrink X when dry

        Vector3 newTargetScale = new Vector3(
            initialScale.x * targetXScale,
            initialScale.y,
            initialScale.z * zScale
        );

        // Lerp to new scale smoothly
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            newTargetScale,
            Time.deltaTime * scaleSpeed
        );

        // === Adjust Z-position so pivot stays grounded during curl ===
        // When it curls (small zScale), shift backward to keep bottom edge fixed.
        float zOffset = (1 - zScale) * 0.5f * initialScale.z;
        Vector3 targetPosition = initialLocalPos + new Vector3(0, 0, zOffset);

        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            targetPosition,
            Time.deltaTime * scaleSpeed
        );
    }
}

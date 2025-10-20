using UnityEngine;

public class ScalePulse : MonoBehaviour
{
    [Header("Glide Scaling")]
    [SerializeField] private float transitionTime = 1.5f;
    public Vector3 scaleAmount = new Vector3(5f, 2f, 5f); // mostly XZ, little Y

    [Header("Y Pulse")]
    [SerializeField] private float[] yScales = { 1.0f, 0.8f, 0.9f, 1.1f };
    [SerializeField] private float pulseTime = 1f; // time to go from one yScale to next

    private Vector3 baseScale;

    // Scaling transition
    private bool isScaling = false;
    private Vector3 startScale;
    private Vector3 targetScale;
    private float elapsedTime = 0f;

    // Y pulse
    private int pulseIndex = 0;
    private float pulseElapsed = 0f;

    void Start()
    {
        baseScale = transform.localScale;
        targetScale = baseScale;
    }

    void Update()
    {
        // --- Smooth X/Z scaling ---
        if (isScaling)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / transitionTime);
            Vector3 currentXYZ = Vector3.Lerp(startScale, targetScale, t);

            // Keep Y from pulse
            transform.localScale = currentXYZ;

            if (t >= 1f)
                isScaling = false;
        }
        else
        {
            // --- Smooth Y pulse ---
            pulseElapsed += Time.deltaTime;
            float yT = pulseElapsed / pulseTime;
            int nextIndex = (pulseIndex + 1) % yScales.Length;
            float yValue = Mathf.Lerp(yScales[pulseIndex], yScales[nextIndex], yT);

            transform.localScale = new Vector3(transform.localScale.x, yValue * targetScale.y, transform.localScale.z);

            if (pulseElapsed >= pulseTime)
            {
                pulseElapsed = 0f;
                pulseIndex = nextIndex;
            }
        }
    }

    public void StartGlide()
    {
        startScale = transform.localScale; // ignore Y
        targetScale = scaleAmount;
        elapsedTime = 0f;
        isScaling = true;
    }

    public void StopGlide()
    {
        startScale = transform.localScale; // ignore Y
        targetScale = baseScale;
        elapsedTime = 0f;
        isScaling = true;
    }
}

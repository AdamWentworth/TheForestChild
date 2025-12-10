using UnityEngine;

/// <summary>
/// Handles smooth scaling for an object with two effects:
/// 1) X/Z glide scaling (StartGlide/StopGlide)
/// 2) Y-axis pulsing (continuous)
/// </summary>
public class ScalePulse : MonoBehaviour
{
    #region Glide Scaling
    [Header("Glide Scaling")]
    [SerializeField] private float transitionTime = 1.5f;        // Time to interpolate X/Z scale
    public Vector3 scaleAmount = new Vector3(5f, 2f, 5f);        // Target X/Z scale during glide
    #endregion

    #region Y-Axis Pulse
    [Header("Y Pulse")]
    [SerializeField] private float[] yScales = { 1.0f, 0.8f, 0.9f, 1.1f }; // Y-axis pulse values
    [SerializeField] private float pulseTime = 1f;                              // Time to go from one Y-scale to next
    #endregion

    #region Runtime Variables
    private Vector3 baseScale;

    // X/Z scaling
    private bool isScaling = false;
    private Vector3 startScale;
    private Vector3 targetScale;
    private float elapsedTime = 0f;

    // Y pulse
    private int pulseIndex = 0;
    private float pulseElapsed = 0f;
    #endregion

    private void Start()
    {
        baseScale = transform.localScale;
        targetScale = baseScale;
    }

    private void Update()
    {
        HandleGlideScaling();
        HandleYPulse();
    }

    #region Glide Scaling Methods
    private void HandleGlideScaling()
    {
        if (!isScaling) return;

        elapsedTime += Time.deltaTime;
        float t = Mathf.Clamp01(elapsedTime / transitionTime);
        Vector3 currentXYZ = Vector3.Lerp(startScale, targetScale, t);

        // Preserve Y pulse value
        transform.localScale = new Vector3(currentXYZ.x, transform.localScale.y, currentXYZ.z);

        if (t >= 1f)
            isScaling = false;
    }

    public void StartGlide()
    {
        startScale = transform.localScale; // X/Z only
        targetScale = scaleAmount;
        elapsedTime = 0f;
        isScaling = true;
    }

    public void StopGlide()
    {
        startScale = transform.localScale; // X/Z only
        targetScale = baseScale;
        elapsedTime = 0f;
        isScaling = true;
    }
    #endregion

    #region Y-Pulse Methods
    private void HandleYPulse()
    {
        if (isScaling) return; // Skip pulse during X/Z glide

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
    #endregion
}

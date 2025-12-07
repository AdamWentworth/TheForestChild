using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Crossfades between two tree objects (same space):
/// - One fades out while the other fades in (alpha).
/// - Colliders switch at a given point in the fade.
/// - Handles SetActive so only one tree is active before and after the transition.
/// </summary>
public class MotherTreeFormCrossfade : MonoBehaviour
{
    [Header("Objects")]
    public GameObject healthyTree;    // TheGreatMotherTree
    public GameObject sickTree;       // TheGreatMotherTreeMouthOpen

    [Header("Fade Settings")]
    public float fadeDuration = 2f;

    [Range(0f, 1f)]
    public float colliderSwitchAt = 0.3f;

    [Tooltip("If true, initialize alpha/colliders in Awake based on current active states.")]
    public bool initializeOnAwake = true;

    [Tooltip("If true, fully hidden tree will be SetActive(false) when fade completes.")]
    public bool deactivateHiddenObject = true;

    private readonly List<Renderer> healthyRenderers = new();
    private readonly List<Renderer> sickRenderers = new();
    private readonly List<Collider> healthyColliders = new();
    private readonly List<Collider> sickColliders = new();

    private bool isTransitioning;
    private bool isCurrentlySick;

    private void Awake()
    {
        CacheComponents();

        if (!initializeOnAwake)
            return;

        // Determine starting state from activeSelf
        bool healthyActive = healthyTree != null && healthyTree.activeSelf;
        bool sickActive    = sickTree    != null && sickTree.activeSelf;

        if (healthyActive && !sickActive)
        {
            // Start healthy visible, sick invisible (your current setup)
            SetRenderersEnabled(healthyRenderers, true);
            SetAlpha(healthyRenderers, 1f);
            SetCollidersEnabled(healthyColliders, true);

            SetRenderersEnabled(sickRenderers, true); // will only show when we SetActive(true)
            SetAlpha(sickRenderers, 0f);
            SetCollidersEnabled(sickColliders, false);

            isCurrentlySick = false;
        }
        else if (!healthyActive && sickActive)
        {
            // Start sick visible, healthy invisible (reverse situation)
            SetRenderersEnabled(sickRenderers, true);
            SetAlpha(sickRenderers, 1f);
            SetCollidersEnabled(sickColliders, true);

            SetRenderersEnabled(healthyRenderers, true);
            SetAlpha(healthyRenderers, 0f);
            SetCollidersEnabled(healthyColliders, false);

            isCurrentlySick = true;
        }
        else
        {
            // Fallback: treat healthy as visible
            SetRenderersEnabled(healthyRenderers, true);
            SetAlpha(healthyRenderers, 1f);
            SetCollidersEnabled(healthyColliders, true);

            SetRenderersEnabled(sickRenderers, true);
            SetAlpha(sickRenderers, 0f);
            SetCollidersEnabled(sickColliders, false);

            isCurrentlySick = false;
        }
    }

    private void CacheComponents()
    {
        healthyRenderers.Clear();
        sickRenderers.Clear();
        healthyColliders.Clear();
        sickColliders.Clear();

        if (healthyTree != null)
        {
            healthyRenderers.AddRange(healthyTree.GetComponentsInChildren<Renderer>(true));
            healthyColliders.AddRange(healthyTree.GetComponentsInChildren<Collider>(true));

            foreach (var r in healthyRenderers)
                r.materials = r.materials; // force instances
        }

        if (sickTree != null)
        {
            sickRenderers.AddRange(sickTree.GetComponentsInChildren<Renderer>(true));
            sickColliders.AddRange(sickTree.GetComponentsInChildren<Collider>(true));

            foreach (var r in sickRenderers)
                r.materials = r.materials;
        }
    }

    private void SetAlpha(List<Renderer> renderers, float alpha)
    {
        foreach (var r in renderers)
        {
            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (!mat.HasProperty("_Color")) continue;

                Color c = mat.color;
                c.a = alpha;
                mat.color = c;
            }
        }
    }

    private void SetRenderersEnabled(List<Renderer> renderers, bool enabled)
    {
        foreach (var r in renderers)
            r.enabled = enabled;
    }

    private void SetCollidersEnabled(List<Collider> colliders, bool enabled)
    {
        foreach (var c in colliders)
            c.enabled = enabled;
    }

    /// <summary>Healthy -> Sick (one-way).</summary>
    public void StartHealthyToSick()
    {
        if (isTransitioning || isCurrentlySick) return;
        StartCoroutine(Crossfade(true));
    }

    /// <summary>Sick -> Healthy (optional reverse).</summary>
    public void StartSickToHealthy()
    {
        if (isTransitioning || !isCurrentlySick) return;
        StartCoroutine(Crossfade(false));
    }

    private IEnumerator Crossfade(bool healthyToSick)
    {
        if (healthyTree == null || sickTree == null)
        {
            Debug.LogWarning("[MotherTreeFormCrossfade] Trees not assigned.");
            yield break;
        }

        isTransitioning = true;
        bool collidersSwitched = false;
        float t = 0f;

        // Ensure both trees are active for the duration of the fade
        if (healthyToSick)
        {
            if (!healthyTree.activeSelf) healthyTree.SetActive(true);
            if (!sickTree.activeSelf)    sickTree.SetActive(true);

            // Ensure starting alpha state
            SetAlpha(healthyRenderers, 1f);
            SetAlpha(sickRenderers, 0f);
        }
        else
        {
            if (!healthyTree.activeSelf) healthyTree.SetActive(true);
            if (!sickTree.activeSelf)    sickTree.SetActive(true);

            SetAlpha(healthyRenderers, 0f);
            SetAlpha(sickRenderers, 1f);
        }

        SetRenderersEnabled(healthyRenderers, true);
        SetRenderersEnabled(sickRenderers, true);

        while (t < fadeDuration)
        {
            float progress = t / fadeDuration;
            float aHealthy = healthyToSick ? 1f - progress : progress;
            float aSick    = healthyToSick ? progress       : 1f - progress;

            SetAlpha(healthyRenderers, aHealthy);
            SetAlpha(sickRenderers, aSick);

            if (!collidersSwitched && progress >= colliderSwitchAt)
            {
                bool enableSick = healthyToSick;
                SetCollidersEnabled(healthyColliders, !enableSick);
                SetCollidersEnabled(sickColliders, enableSick);
                collidersSwitched = true;
            }

            t += Time.deltaTime;
            yield return null;
        }

        // Clamp final state
        if (healthyToSick)
        {
            SetAlpha(healthyRenderers, 0f);
            SetAlpha(sickRenderers, 1f);
            SetCollidersEnabled(healthyColliders, false);
            SetCollidersEnabled(sickColliders, true);

            if (deactivateHiddenObject && healthyTree != null)
                healthyTree.SetActive(false);

            isCurrentlySick = true;
        }
        else
        {
            SetAlpha(healthyRenderers, 1f);
            SetAlpha(sickRenderers, 0f);
            SetCollidersEnabled(healthyColliders, true);
            SetCollidersEnabled(sickColliders, false);

            if (deactivateHiddenObject && sickTree != null)
                sickTree.SetActive(false);

            isCurrentlySick = false;
        }

        isTransitioning = false;
    }
}

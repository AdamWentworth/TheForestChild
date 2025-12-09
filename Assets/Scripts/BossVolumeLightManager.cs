using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class BossVolumeLightManager : MonoBehaviour
{
    public static BossVolumeLightManager Instance;

    [Header("Volume")]
    public Volume volume;
    private ColorAdjustments colorAdjust;

    [Header("Light Levels")]
    public float exposureDark = -0.5f;
    public float exposureLight1 = -0.15f;
    public float exposureLight2 = 0.15f;
    public float exposureLight3 = 0.45f; // fully lit, boss vulnerable

    [Header("Transition")]
    public float transitionSpeed = 1.2f;

    private int activatedLights = 0;

    void Awake()
    {
        Instance = this;

        volume.profile.TryGet(out colorAdjust);
        colorAdjust.postExposure.value = exposureDark;
    }

    public void ActivateLight()
    {
        activatedLights = Mathf.Clamp(activatedLights + 1, 0, 3);
        UpdateExposure();
    }

    private void UpdateExposure()
    {
        float targetExposure = exposureDark;

        switch (activatedLights)
        {
            case 1:
                targetExposure = exposureLight1;
                break;
            case 2:
                targetExposure = exposureLight2;
                break;
            case 3:
                targetExposure = exposureLight3;
                break;
        }

        StopAllCoroutines();
        StartCoroutine(AnimateExposure(targetExposure));
    }

    IEnumerator AnimateExposure(float target)
    {
        float start = colorAdjust.postExposure.value;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * transitionSpeed;
            colorAdjust.postExposure.value = Mathf.Lerp(start, target, t);
            yield return null;
        }

        colorAdjust.postExposure.value = target;
    }
}

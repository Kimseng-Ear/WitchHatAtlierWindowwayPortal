using UnityEngine;
using System.Collections;

public class CinematicFeedbackManager : MonoBehaviour
{
    public static CinematicFeedbackManager Instance;

    [Header("Camera Settings")]
    public float baseFOV = 60f;
    public float fovPulseAmount = 5f;
    public float shakeIntensity = 0.2f;

    [Header("Lighting Settings")]
    public Light environmentFlash;
    
    void Awake() => Instance = this;

    public void RequestChargePulse(Vector3 position)
    {
        StartCoroutine(FOVStep(baseFOV, baseFOV - 2f, 0.2f));
    }

    public void RequestReleaseFeedback(Vector3 position)
    {
        StartCoroutine(ScreenShake(0.1f, shakeIntensity));
        StartCoroutine(FOVStep(baseFOV - 2f, baseFOV + fovPulseAmount, 0.05f));
        StartCoroutine(TriggerFlash(new Color(1, 0.8f, 0.5f), 0.1f));
    }

    public void RequestImpactFeedback(Vector3 position, float intensity = 1.0f)
    {
        StartCoroutine(ScreenShake(0.2f, shakeIntensity * 2.0f * intensity));
    }

    private IEnumerator FOVStep(float start, float end, float duration)
    {
        float t = 0;
        while (t < 1.0f)
        {
            t += Time.deltaTime / duration;
            Camera.main.fieldOfView = Mathf.Lerp(start, end, t);
            yield return null;
        }
        // Return to base
        if (end != baseFOV) StartCoroutine(FOVStep(end, baseFOV, 0.2f));
    }

    private IEnumerator ScreenShake(float duration, float intensity)
    {
        Vector3 originalPos = Camera.main.transform.localPosition;
        float elapsed = 0;
        while (elapsed < duration)
        {
            Camera.main.transform.localPosition = originalPos + Random.insideUnitSphere * intensity;
            elapsed += Time.deltaTime;
            yield return null;
        }
        Camera.main.transform.localPosition = originalPos;
    }

    private IEnumerator TriggerFlash(Color color, float duration)
    {
        if (!environmentFlash) yield break;
        environmentFlash.color = color;
        environmentFlash.intensity = 5f;
        float t = 0;
        while (t < 1.0f)
        {
            t += Time.deltaTime / duration;
            environmentFlash.intensity = Mathf.Lerp(5f, 0f, t);
            yield return null;
        }
    }
}

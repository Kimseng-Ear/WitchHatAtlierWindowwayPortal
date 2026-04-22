using UnityEngine;
using System.Collections;

public class CastingVFXController : MonoBehaviour
{
    public static CastingVFXController Instance;

    [Header("Settings")]
    public GameObject runePrefab;
    public float fadeInSpeed = 10f;
    public float fadeOutSpeed = 2f;
    public float lifetime = 0.5f;

    void Awake() => Instance = this;

    public void TriggerCastingVFX(Vector3 position, Quaternion rotation, Color color)
    {
        GameObject rune = Instantiate(runePrefab, position, rotation);
        StartCoroutine(HandleRuneLifecycle(rune, color));
    }

    private IEnumerator HandleRuneLifecycle(GameObject rune, Color color)
    {
        Material mat = rune.GetComponent<Renderer>().material;
        mat.SetColor("_GlowColor", color);

        // Quick Pop In
        float t = 0;
        Vector3 targetScale = rune.transform.localScale;
        rune.transform.localScale = Vector3.zero;

        while (t < 1.0f)
        {
            t += Time.deltaTime * fadeInSpeed;
            rune.transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, t);
            yield return null;
        }

        yield return new WaitForSeconds(lifetime);

        // Fade Out
        t = 0;
        while (t < 1.0f)
        {
            t += Time.deltaTime * fadeOutSpeed;
            mat.SetFloat("_EmissionIntensity", Mathf.Lerp(2.0f, 0f, t));
            rune.transform.localScale = Vector3.Lerp(targetScale, targetScale * 1.5f, t);
            yield return null;
        }

        Destroy(rune);
    }
}

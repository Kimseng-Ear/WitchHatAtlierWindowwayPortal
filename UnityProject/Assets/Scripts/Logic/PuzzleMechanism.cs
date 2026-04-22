using UnityEngine;
using System.Collections;

public class PuzzleMechanism : MonoBehaviour
{
    [Header("Puzzle Config")]
    public string requiredSpellTag;
    public UnityEvent onPuzzleActivated;
    
    private bool isFrozen = false;
    private float freezeDuration = 5f;

    public void OnIceSpellHit()
    {
        if (gameObject.CompareTag("FrozenPlatform"))
        {
            StartCoroutine(HandleFreeze());
        }
    }

    private IEnumerator HandleFreeze()
    {
        isFrozen = true;
        // Logic to stop animation or movement
        Debug.Log($"{name} frozen in time.");
        yield return new WaitForSeconds(freezeDuration);
        isFrozen = false;
    }

    public void OnGravityPulseHit(Vector3 pulseOrigin, float force)
    {
        if (GetComponent<Rigidbody>())
        {
            GetComponent<Rigidbody>().AddExplosionForce(force, pulseOrigin, 5f);
        }
    }
}

// Sub-component for Beam Reflection
public class ReflectiveMirror : MonoBehaviour
{
    public void ReflectBeam(Vector3 entranceDir, Vector3 hitPoint)
    {
        Vector3 reflectDir = Vector3.Reflect(entranceDir, transform.forward);
        // Cast the reflected beam
        SpellManager.Instance.CastLightning(hitPoint + reflectDir * 0.1f, reflectDir);
    }
}

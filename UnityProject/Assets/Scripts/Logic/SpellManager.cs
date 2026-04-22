using UnityEngine;
using System.Collections.Generic;

public class SpellManager : MonoBehaviour
{
    public static SpellManager Instance;

    [Header("Aiming Parameters")]
    public float maxRange = 50f;
    public float autoTargetRadius = 3f;
    
    [Header("Prefabs")]
    public GameObject fireballPrefab;
    public GameObject lightningVFX;

    void Awake() => Instance = this;

    public void RequestCast(Vector3 handPos, Vector3 handDir, SpellType type)
    {
        Vector3 finalDir = CalculateAimedDirection(handPos, handDir);
        
        switch (type)
        {
            case SpellType.FireBall:
                TriggerFeedback(handPos, handDir, new Color(1, 0.4f, 0));
                SpawnFireball(handPos, finalDir);
                break;
            case SpellType.ChaosPulse: // Lightning
                TriggerFeedback(handPos, handDir, new Color(0, 0.8f, 1));
                ProcessLightning(handPos, finalDir);
                break;
        }
    }

    private void TriggerFeedback(Vector3 pos, Vector3 dir, Color color)
    {
        if (CastingVFXController.Instance)
            CastingVFXController.Instance.TriggerCastingVFX(pos, Quaternion.LookRotation(dir), color);
            
        // Cinematic Camera Shake
        // Assuming a standard shake script exists or using a quick logic
        Camera.main.transform.position += Random.insideUnitSphere * 0.1f;
    }

    private Vector3 CalculateAimedDirection(Vector3 origin, Vector3 handDir)
    {
        // 1. Check for Soft Auto-Target Assist
        // Cast a thick sphere towards the camera's gaze point
        RaycastHit assistHit;
        Ray gazeRay = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        
        if (Physics.SphereCast(gazeRay, autoTargetRadius, out assistHit, maxRange))
        {
            if (assistHit.collider.GetComponent<TargetController>())
            {
                // Snap direction to the target
                return (assistHit.collider.bounds.center - origin).normalized;
            }
        }

        // 2. Fallback to Hand Direction
        return handDir;
    }

    void SpawnFireball(Vector3 pos, Vector3 dir)
    {
        GameObject f = Instantiate(fireballPrefab, pos, Quaternion.LookRotation(dir));
        f.GetComponent<Rigidbody>().velocity = dir * 30f;
        
        // Add instance logic if not already present
        var inst = f.AddComponent<SpellInstance>();
        inst.damage = 25f;
    }

    void ProcessLightning(Vector3 pos, Vector3 dir)
    {
        if (lightningVFX) Instantiate(lightningVFX, pos, Quaternion.LookRotation(dir));
        
        RaycastHit hit;
        if (Physics.Raycast(pos, dir, out hit, maxRange))
        {
            TargetController target = hit.collider.GetComponent<TargetController>();
            if (target) target.TakeDamage(40f, hit.point);
        }
    }
}

public class SpellInstance : MonoBehaviour 
{
    public float damage;
    void OnTriggerEnter(Collider other)
    {
        var target = other.GetComponent<TargetController>();
        if (target)
        {
            target.TakeDamage(damage, other.ClosestPoint(transform.position));
            Destroy(gameObject);
        }
    }
}

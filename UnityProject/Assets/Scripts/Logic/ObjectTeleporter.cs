using UnityEngine;

public class ObjectTeleporter : MonoBehaviour
{
    public Transform otherPortal;
    public DimensionType dimensionType = DimensionType.Normal;
    
    [Header("Stability Settings")]
    public float stability = 100f;
    public float stabilityDecayPerTeleport = 5f;
    
    [Header("Visual Components")]
    public Renderer portalRenderer;
    public ParticleSystem portalParticles;
    public Light stabilityLight;

    private void Update()
    {
        ApplyStabilityVisuals();
        
        if (stability <= 10f)
        {
            TriggerCollapse();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (otherPortal == null) return;

        // Apply Stability Cost
        stability -= stabilityDecayPerTeleport;

        // Apply Dimension
        var handler = other.GetComponent<DimensionPhysicsController>() ?? other.gameObject.AddComponent<DimensionPhysicsController>();
        handler.ApplyDimension(dimensionType);

        // Teleport
        TeleportObject(other.transform);
    }

    void TeleportObject(Transform obj)
    {
        Vector3 relativePos = transform.InverseTransformPoint(obj.position);
        relativePos = Quaternion.Euler(0, 180, 0) * relativePos;
        obj.position = otherPortal.TransformPoint(relativePos);

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 relativeVel = transform.InverseTransformDirection(rb.velocity);
            relativeVel = Quaternion.Euler(0, 180, 0) * relativeVel;
            rb.velocity = otherPortal.TransformDirection(relativeVel);
        }
    }

    void ApplyStabilityVisuals()
    {
        // 70% -> Flicker
        if (stability < 70f)
        {
            float flicker = Mathf.PingPong(Time.time * 10f, 1f);
            portalRenderer.enabled = flicker > 0.2f;
        }

        // 40% -> Distortion
        if (stability < 40f)
        {
            portalRenderer.material.SetFloat("_DistortionStrength", (40f - stability) * 0.05f);
            var main = portalParticles.main;
            main.startColor = Color.red;
        }
    }

    void TriggerCollapse()
    {
        Debug.Log("PORTAL COLLAPSE!");
        // Spawn explosion / Particle Burst
        if (portalParticles) portalParticles.Emit(50);
        Destroy(gameObject);
    }
}

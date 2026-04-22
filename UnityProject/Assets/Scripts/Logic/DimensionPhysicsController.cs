using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DimensionPhysicsController : MonoBehaviour
{
    public DimensionType currentDimension = DimensionType.Normal;
    
    private Rigidbody rb;
    private TrailRenderer trail;
    private PhysicsMaterial iceMaterial;
    private PhysicsMaterial defaultMaterial;
    
    // Time Slow Echo variables
    private Queue<Vector3> positionBuffer = new Queue<Vector3>();
    private int bufferLength = 30;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        trail = GetComponent<TrailRenderer>();
        
        // Setup materials
        iceMaterial = new PhysicsMaterial("Ice") { frictionCombine = PhysicsMaterialCombine.Minimum, dynamicFriction = 0f, staticFriction = 0f };
        defaultMaterial = GetComponent<Collider>().sharedMaterial;
    }

    public void ApplyDimension(DimensionType type)
    {
        StopAllCoroutines();
        currentDimension = type;
        
        // Reset defaults
        if (rb) rb.useGravity = true;
        GetComponent<Collider>().sharedMaterial = defaultMaterial;

        switch (type)
        {
            case DimensionType.Fire:
                StartCoroutine(FireLogic());
                break;
            case DimensionType.Ice:
                ApplyIceLogic();
                break;
            case DimensionType.GravityChaos:
                StartCoroutine(GravityChaosLogic());
                break;
            case DimensionType.TimeSlow:
                StartCoroutine(TimeSlowLogic());
                break;
        }
    }

    // --- FIRE LOGIC ---
    IEnumerator FireLogic()
    {
        // Increase velocity
        if (rb) rb.velocity *= 1.5f;
        
        // Burn particles (mocked with trail color)
        if (trail) trail.startColor = Color.red;
        
        yield return new WaitForSeconds(3.0f);
        
        // Explode
        Debug.Log(name + " exploded in Fire Dimension!");
        GameObject.CreatePrimitive(PrimitiveType.Sphere).transform.position = transform.position; // Mock explosion
        Destroy(gameObject);
    }

    // --- ICE LOGIC ---
    void ApplyIceLogic()
    {
        GetComponent<Collider>().sharedMaterial = iceMaterial;
        if (rb) rb.linearDamping = 0.01f; // Slide easily
        if (trail) trail.startColor = Color.cyan;
    }

    // --- GRAVITY CHAOS LOGIC ---
    IEnumerator GravityChaosLogic()
    {
        if (rb) rb.useGravity = false;
        while (currentDimension == DimensionType.GravityChaos)
        {
            Vector3 randomForce = Random.onUnitSphere * 5f;
            rb.AddForce(randomForce, ForceMode.Acceleration);
            yield return new WaitForFixedUpdate();
        }
    }

    // --- TIME SLOW LOGIC ---
    IEnumerator TimeSlowLogic()
    {
        // Object stays in place for a bit, then echoes movement
        rb.isKinematic = true;
        
        while (currentDimension == DimensionType.TimeSlow)
        {
            positionBuffer.Enqueue(transform.position);
            if (positionBuffer.Count > bufferLength)
            {
                // Play echo (position from 1 second ago)
                transform.position = positionBuffer.Dequeue();
            }
            yield return new WaitForSeconds(0.033f);
        }
        rb.isKinematic = false;
    }
}

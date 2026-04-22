using UnityEngine;
using System.Collections;

public class TargetDummy : MonoBehaviour
{
    [Header("Stats")]
    public float health = 100f;
    public float moveSpeed = 2f;
    
    [Header("State")]
    public bool isFrozen = false;
    public float slowMultiplier = 1f;

    private Rigidbody rb;
    private MeshRenderer meshRenderer;
    private Color originalColor;
    private Vector3 startPos;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null) originalColor = meshRenderer.material.color;
        startPos = transform.position;
    }

    void Update()
    {
        if (isFrozen) return;
        
        // Simple pacing movement
        float pingPong = Mathf.PingPong(Time.time * moveSpeed * slowMultiplier, 6f) - 3f;
        transform.position = startPos + transform.right * pingPong;
    }

    public void OnHit(float damage)
    {
        health -= damage;
        StartCoroutine(HitFlash(Color.white));
        if (health <= 0) Die();
    }

    public void ApplyFreeze(float duration)
    {
        StartCoroutine(FreezeRoutine(duration));
    }

    private IEnumerator FreezeRoutine(float duration)
    {
        isFrozen = true;
        if (meshRenderer) meshRenderer.material.color = new Color(0, 0.5f, 1f, 1f); // Blue frost
        yield return new WaitForSeconds(duration);
        isFrozen = false;
        if (meshRenderer) meshRenderer.material.color = originalColor;
    }

    public void ApplyKnockback(Vector3 force)
    {
        if (rb) rb.AddForce(force, ForceMode.Impulse);
    }

    private IEnumerator HitFlash(Color flashCol)
    {
        if (!meshRenderer) yield break;
        meshRenderer.material.color = flashCol;
        yield return new WaitForSeconds(0.1f);
        if (!isFrozen) meshRenderer.material.color = originalColor;
    }

    void Die()
    {
        // Simple burst logic
        gameObject.SetActive(false);
        Invoke("Respawn", 5f);
    }

    void Respawn()
    {
        health = 100f;
        transform.position = startPos;
        gameObject.SetActive(true);
    }
}

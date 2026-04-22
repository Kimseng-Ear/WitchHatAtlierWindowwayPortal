using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public enum TargetType { Static, Moving, FloatingOrb }

public class TargetController : MonoBehaviour
{
    [Header("Configuration")]
    public TargetType type;
    public float maxHealth = 100f;
    public float currentHealth;
    
    [Header("Movement")]
    public float moveSpeed = 2f;
    public float moveRange = 5f;
    public float floatAmplitude = 0.5f;

    [Header("UI & Visuals")]
    public Slider hpBar;
    public GameObject damageTextPrefab;
    public GameObject hitVFX;
    public GameObject deathVFX;

    private Vector3 startPos;
    private MeshRenderer meshRenderer;
    private Color originalColor;
    private bool isDead = false;

    void OnEnable()
    {
        startPos = transform.position;
        currentHealth = maxHealth;
        isDead = false;
        if (hpBar) hpBar.value = 1f;
        
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer) originalColor = meshRenderer.material.color;
    }

    void Update()
    {
        if (isDead) return;
        HandleMovement();
    }

    void HandleMovement()
    {
        switch (type)
        {
            case TargetType.Moving:
                float x = Mathf.PingPong(Time.time * moveSpeed, moveRange * 2) - moveRange;
                transform.position = startPos + transform.right * x;
                break;
            
            case TargetType.FloatingOrb:
                float y = Mathf.Sin(Time.time * moveSpeed) * floatAmplitude;
                float drift = Mathf.Cos(Time.time * (moveSpeed * 0.5f)) * (moveRange * 0.5f);
                transform.position = startPos + new Vector3(drift, y, 0);
                break;
        }
    }

    public void TakeDamage(float damage, Vector3 hitPoint)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (hpBar) hpBar.value = currentHealth / maxHealth;

        // Hit Feedback
        StartCoroutine(HitFeedbackRoutine());
        if (hitVFX) Instantiate(hitVFX, hitPoint, Quaternion.identity);
        SpawnDamageText(damage, hitPoint);

        // Global Cinematic Feedback
        CinematicFeedbackManager.Instance?.RequestImpactFeedback(hitPoint, damage / 50f);

        if (currentHealth <= 0) Die();
    }

    private IEnumerator HitFeedbackRoutine()
    {
        // 1. Flash
        if (meshRenderer) meshRenderer.material.color = Color.white;
        // 2. Shake
        transform.localScale *= 1.1f;
        yield return new WaitForSeconds(0.1f);
        if (meshRenderer) meshRenderer.material.color = originalColor;
        transform.localScale /= 1.1f;
    }

    void SpawnDamageText(float damage, Vector3 pos)
    {
        // Use pooling in production
        GameObject popup = Instantiate(damageTextPrefab, pos + Vector3.up, Quaternion.identity);
        popup.GetComponentInChildren<TextMeshPro>().text = damage.ToString();
    }

    void Die()
    {
        isDead = true;
        if (deathVFX) Instantiate(deathVFX, transform.position, Quaternion.identity);
        
        // Notify any global managers/counters
        CombatController.Instance?.OnTargetDestroyed();
        
        // Hide and Respawn
        gameObject.SetActive(false);
        Invoke("Respawn", Random.Range(3f, 5f));
    }

    void Respawn()
    {
        gameObject.SetActive(true);
    }
}

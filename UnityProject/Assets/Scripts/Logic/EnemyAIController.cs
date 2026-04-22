using UnityEngine;

public enum EnemyType { Shadow, PortalMaster, Tank }

public class EnemyAIController : MonoBehaviour
{
    [Header("Configuration")]
    public EnemyType type;
    public float health = 100f;
    public float moveSpeed = 3f;
    
    private Transform player;
    private Rigidbody rb;
    private float teleportTimer = 0f;

    void Start()
    {
        player = Camera.main.transform;
        rb = GetComponent<Rigidbody>();
        
        // Initialize based on type
        if (type == EnemyType.Tank) { health = 300f; moveSpeed = 1f; }
        if (type == EnemyType.Shadow) { health = 50f; moveSpeed = 5f; }
    }

    void Update()
    {
        MoveTowardsPlayer();

        if (type == EnemyType.PortalMaster)
        {
            HandlePortalAbilities();
        }
    }

    void MoveTowardsPlayer()
    {
        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0;
        rb.velocity = dir * moveSpeed;
    }

    void HandlePortalAbilities()
    {
        teleportTimer += Time.deltaTime;
        if (teleportTimer > 8f)
        {
            // Simple random teleport for master
            transform.position += Random.insideUnitSphere * 10f;
            teleportTimer = 0f;
        }
    }

    public void TakeDamage(float amount, SpellType source)
    {
        float multiplier = 1f;

        // Weakness mapping
        if (type == EnemyType.Shadow && source == SpellType.FireBall) multiplier = 3f;
        if (type == EnemyType.Tank && source == SpellType.ChaosPulse) multiplier = 2f; // Lightning weakness

        health -= amount * multiplier;
        if (health <= 0) Die();
    }

    void Die()
    {
        // VFX and Score logic
        Destroy(gameObject);
    }
}

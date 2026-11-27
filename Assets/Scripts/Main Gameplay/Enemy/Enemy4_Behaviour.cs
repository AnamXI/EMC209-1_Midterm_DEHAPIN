using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class EnemyDash_Behaviour : NetworkBehaviour, IEnemyDamageable
{
    [Header("References")]
    [SerializeField] private GameObject enemySpaceshipVisuals; // visuals of Enemy
    [SerializeField] private GameObject enemyExplosion; // GameObject with explosion animation

    [Header("Enemy 4 Movement")]
    private float moveSpeed = 0.5f; // move speed of Enemy
    private float pauseBeforeDash = 1f; // pause before dash
    private float dashSpeed = 9f; // dash speed 

    [Header("Enemy Combat Stats")]
    private int enemyMaxHealth = 1; // amount of player bullets it takes to kill
    private int enemyCurrentHealth; // current health variable for Enemy 
    private bool isDeadEnemy4 = false; // current health variable for Enemy
    private bool hasUnregistered = false;
    private int lastDamageFrame = -1;

    [Header("Enemy 4 Death Settings")]
    private float explosionDuration = 0.3f; // duration in seconds to wait for the explosion animation to finish before destroying the Enemy

    private bool hasStartedEnemy4Routine = false; // bool variable to determine enemy routine start

    public override void OnNetworkSpawn()
    {
        if (enemyExplosion != null)
        {
            enemyExplosion.SetActive(false);
        }
        
        if (!IsServer) return;

        SetEnemyHealth();
    }

    void Update()
    {
        if (!IsServer) return;

        MoveEnemy4();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer) return;

        HandleCollisionEnemy4(collision);
    }

    private void SetEnemyHealth()
    {
        enemyCurrentHealth = enemyMaxHealth;

        // ensures enemy explosion is set to false
        if (enemyExplosion != null)
        {
            enemyExplosion.SetActive(false);
        }
    }

    private void StartEnemy4Routine()
    {
        if (hasStartedEnemy4Routine || isDeadEnemy4) return;
        hasStartedEnemy4Routine = true;

        // Enemy 4 dash coroutine
        StartCoroutine(Enemy4DashRoutine());
    }

    // handles the enemy patter routine: normal move speed > short pause > dash
    private IEnumerator Enemy4DashRoutine()
    {
        moveSpeed = 0; // movement set to 0 to pause
        yield return new WaitForSeconds(pauseBeforeDash); // movement pause duration
        moveSpeed = dashSpeed; // set movement speed to dash speed
    }

    private void MoveEnemy4()
    {
        if (isDeadEnemy4) return;

        transform.Translate(Vector2.right * (moveSpeed * Time.deltaTime));
    }

    // method called in player bullet script upon collision
    public void TakeDamage(int damageAmount)
    {
        if (!IsServer || !IsSpawned || isDeadEnemy4) return;

        // Ignore duplicate hits occurring in the exact same frame tick
        if (Time.frameCount == lastDamageFrame) return;
        lastDamageFrame = Time.frameCount;

        enemyCurrentHealth -= damageAmount; // deduct damage from the bomb's current health

        if (enemyCurrentHealth <= 0)
        {
            Enemy4Death();
        }
    }

    private void HandleCollisionEnemy4(Collider2D collision)
    {
        switch (collision.tag)
        {
            case "StartEnemy4Routine": // enemy starts its routine after hitting an invisible wall with this tag
                StartEnemy4Routine();
                break;
            case "Player":
                Enemy4Death(); // if hits player, enemy instant death
                break;
            case "InvisibleWall2.5": // instantly destroys Enemy GameObject via collider outside camera view
                NotifyManagerOnDeath();
                NetworkObject netObj = GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
                else Destroy(gameObject);
                break;
            default:
                break;
        }
    }

    // calls a method under GameManager to decrease recorded enemy length
    public void NotifyManagerOnDeath()
    {
        if (!IsServer || hasUnregistered) return;
        hasUnregistered = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.UnregisterEnemy();
        }
    }

    private void Enemy4Death()
    {
        if (isDeadEnemy4) return;
        
        isDeadEnemy4 = true;

        NotifyManagerOnDeath();

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(); // gets all colliders in the GameObject and its children
        foreach (Collider2D col in colliders)
        {
            col.enabled = false;
        }

        StopAllCoroutines(); // stop all coroutines immediately
        ShowDeathVisualsClientRpc(); 
        StartCoroutine(DestroySequence()); // waits for the explosion animation to finish, then destroy the entire Enemy4 parent object (which includes everything in Enemy 4)
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowDeathVisualsClientRpc()
    {
        // hides the spaceship visuals (sprite, exhausts, spawner) so it won't be seen after the explosion animation started
        if (enemySpaceshipVisuals != null)
        {
            enemySpaceshipVisuals.SetActive(false);
        }

        // enables the explosion animation gameObject
        if (enemyExplosion != null)
        {
            enemyExplosion.SetActive(true);
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void HideDeathVisualsClientRpc()
    {
        if (enemyExplosion != null)
        {
            enemyExplosion.SetActive(false);
        }
    }

    private IEnumerator DestroySequence()
    {
        yield return new WaitForSeconds(explosionDuration); // given duration for the Enemy Explosion set to Active before destrying the main parent Enemy 4 GameObject

        NetworkObject netObj = GetComponent<NetworkObject>();
        if (netObj != null && netObj.IsSpawned)
        {
            HideDeathVisualsClientRpc();
            netObj.Despawn(true);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
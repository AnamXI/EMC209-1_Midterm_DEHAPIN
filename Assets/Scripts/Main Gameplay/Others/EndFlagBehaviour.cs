using UnityEngine;
using Unity.Netcode;

public class EndFlagBehaviour : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 0.5f; // Match or slightly trail your wave/enemy pace

    private bool hasTriggeredWin = false;

    void Update()
    {
        if (!IsServer || hasTriggeredWin) return;

        transform.Translate(Vector2.left * (moveSpeed * Time.deltaTime));
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer || hasTriggeredWin) return;

        if (collision.CompareTag("InvisibleWall2"))
        {
            hasTriggeredWin = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerWin();
            }

            NetworkObject netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned)
            {
                netObj.Despawn(true);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}

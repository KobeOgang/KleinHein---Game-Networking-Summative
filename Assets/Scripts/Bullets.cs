using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class Bullets : MonoBehaviourPunCallbacks
{
    [Header("Bullet Settings")]
    [SerializeField] private float bulletSpeed = 10f;
    [SerializeField] private float bulletLifetime = 3f;
    [SerializeField] private int damage = 20;

    [Header("Collision Detection")]
    [SerializeField] private float raycastDistance = 0.5f;
    [SerializeField] private LayerMask collisionLayers;

    private Vector2 direction;
    private Rigidbody2D rb;
    private bool isDestroyed = false;
    private int shooterViewID;
    private Vector2 lastPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (photonView.Owner != null)
        {
            shooterViewID = photonView.Owner.ActorNumber;
        }

        StartCoroutine(DestroyAfterLifetime());
        lastPosition = transform.position;
    }

    void Start()
    {
        if (direction != Vector2.zero)
        {
            rb.velocity = direction * bulletSpeed;
        }
    }

    void FixedUpdate()
    {
        if (isDestroyed) return;
        if (!photonView.IsMine) return;

        CheckRaycastCollision();
        lastPosition = transform.position;
    }

    private void CheckRaycastCollision()
    {
        Vector2 currentPosition = transform.position;
        float distanceMoved = Vector2.Distance(lastPosition, currentPosition);

        if (distanceMoved > 0.01f)
        {
            RaycastHit2D hit = Physics2D.Raycast(
                lastPosition,
                direction,
                distanceMoved + raycastDistance,
                collisionLayers
            );

            if (hit.collider != null)
            {
                HandleHit(hit.collider);
            }
        }
    }

    private void HandleHit(Collider2D other)
    {
        if (isDestroyed) return;

        if (other.CompareTag("Wall"))
        {
            Debug.Log($"💥 Bullet hit wall (raycast): {other.name}");
            DestroyBullet();
            return;
        }

        if (other.CompareTag("Player"))
        {
            PlayerHealth targetHealth = other.GetComponent<PlayerHealth>();
            PhotonView targetPhotonView = other.GetComponent<PhotonView>();

            if (targetHealth != null && targetPhotonView != null)
            {
                if (targetPhotonView.Owner.ActorNumber == shooterViewID)
                {
                    Debug.Log("🚫 Can't shoot yourself!");
                    return;
                }

                targetPhotonView.RPC("TakeDamage", RpcTarget.All, damage, shooterViewID);

                Debug.Log($"💥 {photonView.Owner.NickName}'s bullet hit {targetPhotonView.Owner.NickName} for {damage} damage!");

                DestroyBullet();
            }
        }
    }

    private System.Collections.IEnumerator DestroyAfterLifetime()
    {
        yield return new WaitForSeconds(bulletLifetime);
        DestroyBullet();
    }

    public void SetDirection(Vector2 shootDirection)
    {
        direction = shootDirection.normalized;
        if (rb != null)
        {
            rb.velocity = direction * bulletSpeed;
        }
    }

    [PunRPC]
    public void SetBulletColor(float r, float g, float b)
    {
        Color bulletColor = new Color(r, g, b, 1f);
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = bulletColor;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDestroyed) return;
        if (!photonView.IsMine) return;

        HandleHit(other);
    }

    private void DestroyBullet()
    {
        if (isDestroyed) return;

        isDestroyed = true;

        if (photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && direction != Vector2.zero)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, (Vector2)transform.position + direction * raycastDistance);
        }
    }
}

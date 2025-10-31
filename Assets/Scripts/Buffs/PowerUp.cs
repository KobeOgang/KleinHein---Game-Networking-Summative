using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public abstract class PowerUp : MonoBehaviourPunCallbacks
{
    [Header("Power-Up Settings")]
    [SerializeField] protected float effectDuration = 10f;
    [SerializeField] protected AudioClip pickupSound;

    protected bool isAvailable = true;
    protected SpriteRenderer spriteRenderer;
    protected Collider2D powerUpCollider;
    protected PowerUpSpawner assignedSpawner;

    protected virtual void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        powerUpCollider = GetComponent<Collider2D>();
        Debug.Log($"🎁 PowerUp {gameObject.name} created at {transform.position}");
    }

    public void SetSpawner(PowerUpSpawner spawner)
    {
        assignedSpawner = spawner;
        Debug.Log($"🎁 PowerUp {gameObject.name} assigned to spawner at {spawner.transform.position}");
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (!isAvailable) return;
        if (!other.CompareTag("Player")) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        // Only the player who picked it up can trigger the effect
        PhotonView playerPhotonView = other.GetComponent<PhotonView>();
        if (playerPhotonView != null && playerPhotonView.IsMine)
        {
            if (CanUse(playerHealth))
            {
                Debug.Log($"🎁 {playerPhotonView.Owner.NickName} triggered pickup of {gameObject.name}");
                photonView.RPC("PickupPowerUp", RpcTarget.All, playerPhotonView.Owner.ActorNumber);
            }
        }
    }

    [PunRPC]
    protected virtual void PickupPowerUp(int playerActorNumber)
    {
        if (!isAvailable) return;

        isAvailable = false;
        Debug.Log($"🎁 PickupPowerUp RPC called for {gameObject.name}");

        // Find the player who picked it up
        Player targetPlayer = null;
        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (player.ActorNumber == playerActorNumber)
            {
                targetPlayer = player;
                break;
            }
        }

        if (targetPlayer != null)
        {
            // Find player GameObject
            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            foreach (GameObject playerObj in players)
            {
                PhotonView pv = playerObj.GetComponent<PhotonView>();
                if (pv != null && pv.Owner.ActorNumber == playerActorNumber)
                {
                    ApplyEffect(playerObj);
                    Debug.Log($"⚡ Applied effect to {targetPlayer.NickName}");
                    break;
                }
            }
        }

        // Notify the spawner that this power-up was picked up (direct call, no RPC needed)
        if (assignedSpawner != null)
        {
            Debug.Log($"🎁 Notifying spawner about pickup");
            assignedSpawner.OnPowerUpPickedUp();
        }
        else
        {
            Debug.LogWarning($"🎁 No assigned spawner for {gameObject.name}!");
        }

        // Destroy the power-up
        if (photonView.IsMine)
        {
            Debug.Log($"🎁 Destroying {gameObject.name}");
            PhotonNetwork.Destroy(gameObject);
        }
    }

    protected abstract bool CanUse(PlayerHealth playerHealth);
    protected abstract void ApplyEffect(GameObject player);
}

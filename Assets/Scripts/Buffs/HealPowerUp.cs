using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class HealPowerUp : PowerUp
{
    [Header("Heal Settings")]
    [SerializeField] private int healAmount = 50;
    [SerializeField] private Color healEffectColor = Color.green;
    [SerializeField] private float visualEffectDuration = 0.3f;

    protected override bool CanUse(PlayerHealth playerHealth)
    {
        return playerHealth.IsAlive && playerHealth.CurrentHealth < playerHealth.MaxHealth;
    }

    protected override void ApplyEffect(GameObject player)
    {
        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            PhotonView playerPhotonView = player.GetComponent<PhotonView>();
            if (playerPhotonView != null)
            {
                // Apply heal effect
                playerPhotonView.RPC("Heal", RpcTarget.All, healAmount);
                Debug.Log($"{playerPhotonView.Owner.NickName} picked up heal power-up (+{healAmount} HP)");

                // Play sound effect
                if (playerPhotonView.IsMine)
                    AudioManager.Instance.PlayHealSFX();

                // Show visual effect on all clients using visualEffectDuration
                playerPhotonView.RPC("ShowHealEffect", RpcTarget.All, visualEffectDuration, healEffectColor.r, healEffectColor.g, healEffectColor.b);
            }
        }
    }
}

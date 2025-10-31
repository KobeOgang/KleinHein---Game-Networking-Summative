using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class AttackSpeedPowerUp : PowerUp
{
    [Header("Attack Speed Settings")]
    [SerializeField] private float speedMultiplier = 2f;
    [SerializeField] private int buffedBulletCount = 20;
    [SerializeField] private Color speedEffectColor = Color.red;

    protected override bool CanUse(PlayerHealth playerHealth)
    {
        return playerHealth.IsAlive;
    }

    protected override void ApplyEffect(GameObject player)
    {
        PlayerShooting playerShooting = player.GetComponent<PlayerShooting>();
        if (playerShooting != null)
        {
            PhotonView playerPhotonView = player.GetComponent<PhotonView>();
            if (playerPhotonView != null)
            {
                playerPhotonView.RPC("ApplyAttackSpeedBuff", RpcTarget.All, speedMultiplier, buffedBulletCount);
                playerPhotonView.RPC("ShowAttackSpeedVisualEffect", RpcTarget.All, speedEffectColor.r, speedEffectColor.g, speedEffectColor.b);

                Debug.Log($"⚡ {playerPhotonView.Owner.NickName} got attack speed boost (x{speedMultiplier} for {buffedBulletCount} bullets)");

                if (playerPhotonView.IsMine)
                    AudioManager.Instance.PlaySpeedSFX();
            }
        }
    }
}

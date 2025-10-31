using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class PlayerShooting : MonoBehaviourPunCallbacks
{
    [Header("Shooting Settings")]
    [SerializeField] private Transform gunTransform;
    [SerializeField] private float fireRate = 0.3f;

    [Header("Gun Offset")]
    [SerializeField] private Vector2 gunTipOffset = new Vector2(0.5f, 0f);

    [Header("Muzzle Flash")]
    [SerializeField] private Animator muzzleFlashAnimator;

    [Header("Camera Shake")]
    [SerializeField] private bool enableCameraShake = true;
    [SerializeField] private float shakeForce = 0.5f;

    [Header("Attack Speed Buff")]
    [SerializeField] private float baseFireRate = 0.3f;
    [SerializeField] private float currentFireRateMultiplier = 1f;

    private int buffedBulletsRemaining = 0;
    private bool hasAttackSpeedBuff = false;
    private Coroutine visualEffectCoroutine;

    private float lastShotTime = 0f;
    private Camera mainCamera;
    private Color bulletColor = Color.white;

    void Start()
    {
        mainCamera = Camera.main;
        baseFireRate = fireRate;

        if (gunTransform == null)
        {
            gunTransform = transform.Find("Gun");
        }

        if (muzzleFlashAnimator == null)
        {
            Transform muzzleFlash = gunTransform?.Find("MuzzleFlash");
            if (muzzleFlash != null)
            {
                muzzleFlashAnimator = muzzleFlash.GetComponent<Animator>();
            }
        }

        PlayerNetworkController networkController = GetComponent<PlayerNetworkController>();
        if (networkController != null)
        {
            SpriteRenderer characterRenderer = networkController.GetCharacterSpriteRenderer();
            if (characterRenderer != null)
            {
                bulletColor = characterRenderer.color;
                Debug.Log($"Bullet color initialized to: {bulletColor}");
            }
        }
    }

    void Update()
    {
        if (photonView.IsMine)
        {
            HandleShooting();
        }
    }

    public void SetBulletColor(Color color)
    {
        bulletColor = color;
    }

    private void HandleShooting()
    {
        if (Time.time - lastShotTime < fireRate)
            return;

        if (Input.GetMouseButton(0))
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        if (gunTransform == null)
        {
            return;
        }

        Vector3 shootPosition = CalculateGunTipPosition();
        Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 shootDirection = (mouseWorldPos - (Vector2)shootPosition).normalized;

        GameObject bullet = PhotonNetwork.Instantiate("Bullet", shootPosition, gunTransform.rotation);

        Bullets bulletScript = bullet.GetComponent<Bullets>();
        if (bulletScript != null)
        {
            bulletScript.SetDirection(shootDirection);

            PhotonView bulletPhotonView = bullet.GetComponent<PhotonView>();
            if (bulletPhotonView != null)
            {
                bulletPhotonView.RPC("SetBulletColor", RpcTarget.All, bulletColor.r, bulletColor.g, bulletColor.b);
            }
        }

        PlayMuzzleFlash();
        TriggerCameraShake();

        photonView.RPC("PlayGunshotSFXNetworked", RpcTarget.All);

        lastShotTime = Time.time;

        if (hasAttackSpeedBuff && buffedBulletsRemaining > 0)
        {
            buffedBulletsRemaining--;
            Debug.Log($"⚡ Buffed bullets remaining: {buffedBulletsRemaining}");

            if (buffedBulletsRemaining <= 0)
            {
                EndAttackSpeedBuff();
            }
        }
    }

    private void PlayMuzzleFlash()
    {
        if (muzzleFlashAnimator != null)
        {
            muzzleFlashAnimator.SetTrigger("shoot");
        }
    }

    private void TriggerCameraShake()
    {
        if (enableCameraShake && CameraShakeManager.Instance != null)
        {
            CameraShakeManager.Instance.ShakeCamera(shakeForce);
        }
    }

    private Vector3 CalculateGunTipPosition()
    {
        Vector3 gunTipWorld = gunTransform.position + gunTransform.TransformDirection(gunTipOffset);
        return gunTipWorld;
    }

    void OnDrawGizmosSelected()
    {
        if (gunTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(CalculateGunTipPosition(), 0.1f);
        }
    }

    [PunRPC]
    public void ApplyAttackSpeedBuff(float multiplier, int bulletCount)
    {
        hasAttackSpeedBuff = true;
        buffedBulletsRemaining = bulletCount;
        currentFireRateMultiplier = multiplier;
        fireRate = baseFireRate / multiplier;

        Debug.Log($"⚡ Attack speed buff applied: {bulletCount} bullets at x{multiplier} speed");
    }

    private void EndAttackSpeedBuff()
    {
        hasAttackSpeedBuff = false;
        buffedBulletsRemaining = 0;
        currentFireRateMultiplier = 1f;
        fireRate = baseFireRate;

        if (visualEffectCoroutine != null)
        {
            StopCoroutine(visualEffectCoroutine);
            visualEffectCoroutine = null;
            RestoreOriginalColors();
        }

        Debug.Log($"⚡ Attack speed buff ended");
    }

    [PunRPC]
    public void ShowAttackSpeedVisualEffect(float r, float g, float b)
    {
        Color effectColor = new Color(r, g, b, 1f);

        if (visualEffectCoroutine != null)
        {
            StopCoroutine(visualEffectCoroutine);
        }

        visualEffectCoroutine = StartCoroutine(ShowSpeedEffectCoroutine(effectColor));
    }

    private System.Collections.IEnumerator ShowSpeedEffectCoroutine(Color effectColor)
    {
        PlayerNetworkController networkController = GetComponent<PlayerNetworkController>();
        SpriteRenderer characterRenderer = networkController?.GetCharacterSpriteRenderer();
        Transform gunTransform = transform.Find("Gun");
        SpriteRenderer gunRenderer = gunTransform?.GetComponent<SpriteRenderer>();

        if (characterRenderer != null)
        {
            Color originalPlayerColor = characterRenderer.color;
            Color originalGunColor = gunRenderer?.color ?? Color.white;

            float elapsed = 0f;
            while (hasAttackSpeedBuff)
            {
                float t = Mathf.PingPong(elapsed * 2f, 1f);
                Color currentColor = Color.Lerp(originalPlayerColor, effectColor, t);

                characterRenderer.color = currentColor;
                if (gunRenderer != null)
                    gunRenderer.color = currentColor;

                elapsed += Time.deltaTime;
                yield return null;
            }

            characterRenderer.color = originalPlayerColor;
            if (gunRenderer != null)
                gunRenderer.color = originalGunColor;
        }

        visualEffectCoroutine = null;
    }

    private void RestoreOriginalColors()
    {
        PlayerNetworkController networkController = GetComponent<PlayerNetworkController>();
        SpriteRenderer characterRenderer = networkController?.GetCharacterSpriteRenderer();
        Transform gunTransform = transform.Find("Gun");
        SpriteRenderer gunRenderer = gunTransform?.GetComponent<SpriteRenderer>();

        if (characterRenderer != null)
        {
            characterRenderer.color = networkController.GetCurrentAvatarColor();
        }

        if (gunRenderer != null)
        {
            gunRenderer.color = Color.white;
        }
    }

    [PunRPC]
    private void PlayGunshotSFXNetworked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGunshotSFX();
        }
    }
}

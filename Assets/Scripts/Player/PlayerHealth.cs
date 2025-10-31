using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;

public class PlayerHealth : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("UI References")]
    [SerializeField] private Slider mainHealthBar;
    [SerializeField] private GameObject miniHealthBarPrefab;

    [Header("Damage Visual")]
    [SerializeField] private float damageFlashDuration = 0.2f;
    [SerializeField] private Color damageFlashColor = Color.red;

    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 2f;

    private GameObject miniHealthBarInstance;
    private SpriteRenderer playerRenderer;
    private PlayerNetworkController networkController;
    private bool isFlashing = false;
    private bool isDead = false;

    public System.Action<int, int> OnHealthChanged;
    public System.Action OnPlayerDied;

    void Start()
    {
        currentHealth = maxHealth;
        networkController = GetComponent<PlayerNetworkController>();

        if (networkController != null)
        {
            playerRenderer = networkController.GetCharacterSpriteRenderer();
        }

        SetupHealthBars();
        UpdateHealthDisplay();
    }

    private Color GetCurrentPlayerColor()
    {
        if (networkController != null)
        {
            return networkController.GetCurrentAvatarColor();
        }
        return playerRenderer != null ? playerRenderer.color : Color.white;
    }

    private void SetupHealthBars()
    {
        if (photonView.IsMine)
        {
            if (mainHealthBar == null)
            {
                GameObject healthBarGO = GameObject.Find("HealthBar");
                if (healthBarGO != null)
                {
                    mainHealthBar = healthBarGO.GetComponent<Slider>();
                }
            }
        }
        else
        {
            CreateMiniHealthBar();
        }
    }

    private void CreateMiniHealthBar()
    {
        if (miniHealthBarPrefab != null)
        {
            miniHealthBarInstance = Instantiate(miniHealthBarPrefab, transform);

            Vector3 offset = new Vector3(0, 1.2f, 0);
            miniHealthBarInstance.transform.localPosition = offset;

            miniHealthBarInstance.SetActive(false);

            Debug.Log($"Created mini health bar for {photonView.Owner.NickName}");
        }
    }

    [PunRPC]
    public void TakeDamage(int damage, int shooterViewID)
    {
        if (!photonView.IsMine) return;
        if (isDead) return;

        int oldHealth = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - damage);

        Debug.Log($"💔 {photonView.Owner.NickName} took {damage} damage. Health: {currentHealth}/{maxHealth}");

        StartCoroutine(DamageFlash());

        UpdateHealthDisplay();

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0 && oldHealth > 0)
        {
            photonView.RPC("NotifyKiller", RpcTarget.All, shooterViewID);
            Die();
        }
    }

    [PunRPC]
    private void NotifyKiller(int killerActorNumber)
    {
        foreach (GameObject playerObj in GameObject.FindGameObjectsWithTag("Player"))
        {
            PhotonView pv = playerObj.GetComponent<PhotonView>();
            if (pv != null && pv.Owner.ActorNumber == killerActorNumber)
            {
                PlayerStats stats = playerObj.GetComponent<PlayerStats>();
                if (stats != null && pv.IsMine)
                {
                    stats.AddKill();
                }
                break;
            }
        }
    }

    [PunRPC]
    public void Heal(int healAmount)
    {
        if (!photonView.IsMine) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + healAmount);
        UpdateHealthDisplay();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"💚 {photonView.Owner.NickName} healed {healAmount}. Health: {currentHealth}/{maxHealth}");
    }

    [PunRPC]
    public void ShowHealEffect(float duration, float r, float g, float b)
    {
        StartCoroutine(HealFlash(duration, new Color(r, g, b, 1f)));
    }

    private void UpdateHealthDisplay()
    {
        if (photonView.IsMine && mainHealthBar != null)
        {
            mainHealthBar.value = (float)currentHealth / maxHealth;
        }

        if (!photonView.IsMine && miniHealthBarInstance != null)
        {
            bool shouldShow = currentHealth < maxHealth && !isDead;
            miniHealthBarInstance.SetActive(shouldShow);

            if (shouldShow)
            {
                Slider miniSlider = miniHealthBarInstance.GetComponentInChildren<Slider>();
                if (miniSlider != null)
                {
                    miniSlider.value = (float)currentHealth / maxHealth;
                }
            }
        }
    }

    private IEnumerator DamageFlash()
    {
        if (isFlashing || playerRenderer == null) yield break;

        isFlashing = true;
        Color originalColor = GetCurrentPlayerColor();
        playerRenderer.color = damageFlashColor;

        yield return new WaitForSeconds(damageFlashDuration);

        playerRenderer.color = originalColor;
        isFlashing = false;
    }

    private IEnumerator HealFlash(float duration, Color healColor)
    {
        if (isFlashing || playerRenderer == null) yield break;

        isFlashing = true;
        Color originalColor = GetCurrentPlayerColor();
        playerRenderer.color = healColor;

        yield return new WaitForSeconds(duration);

        playerRenderer.color = originalColor;
        isFlashing = false;
    }

    private void Die()
    {
        Debug.Log($"💀 {photonView.Owner.NickName} died!");

        OnPlayerDied?.Invoke();

        if (photonView.IsMine)
        {
            photonView.RPC("HidePlayer", RpcTarget.All);
            StartCoroutine(RespawnAfterDelay(respawnDelay));
        }
    }

    [PunRPC]
    private void HidePlayer()
    {
        isDead = true;

        GetComponent<PlayerMovement>().enabled = false;
        GetComponent<PlayerShooting>().enabled = false;
        GetComponent<Collider2D>().enabled = false;

        if (networkController != null)
        {
            SpriteRenderer characterRenderer = networkController.GetCharacterSpriteRenderer();
            if (characterRenderer != null)
            {
                characterRenderer.enabled = false;
            }
        }

        Transform gunTransform = transform.Find("Gun");
        if (gunTransform != null)
        {
            SpriteRenderer gunRenderer = gunTransform.GetComponent<SpriteRenderer>();
            if (gunRenderer != null)
            {
                gunRenderer.enabled = false;
            }
        }

        if (miniHealthBarInstance != null)
            miniHealthBarInstance.SetActive(false);

        Debug.Log($"🚫 {photonView.Owner.NickName} is hidden!");
    }

    private IEnumerator RespawnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (photonView.IsMine)
        {
            Vector3 spawnPosition = GameManager.Instance.GetRandomSpawnPosition();
            transform.position = spawnPosition;

            photonView.RPC("ShowPlayer", RpcTarget.All);
        }
    }

    [PunRPC]
    private void ShowPlayer()
    {
        isDead = false;
        currentHealth = maxHealth;
        UpdateHealthDisplay();

        GetComponent<PlayerMovement>().enabled = true;
        GetComponent<PlayerShooting>().enabled = true;
        GetComponent<Collider2D>().enabled = true;

        if (networkController != null)
        {
            SpriteRenderer characterRenderer = networkController.GetCharacterSpriteRenderer();
            if (characterRenderer != null)
            {
                characterRenderer.enabled = true;
            }
        }


        if (photonView.IsMine && mainHealthBar != null)
            mainHealthBar.gameObject.SetActive(true);

        Debug.Log($"🔄 {photonView.Owner.NickName} respawned!");
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(currentHealth);
            stream.SendNext(maxHealth);
            stream.SendNext(isDead);
        }
        else
        {
            currentHealth = (int)stream.ReceiveNext();
            maxHealth = (int)stream.ReceiveNext();
            isDead = (bool)stream.ReceiveNext();

            if (!photonView.IsMine)
            {
                UpdateHealthDisplay();
            }
        }
    }

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public float HealthPercentage => (float)currentHealth / maxHealth;
    public bool IsAlive => currentHealth > 0 && !isDead;
}

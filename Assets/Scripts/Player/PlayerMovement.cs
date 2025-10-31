using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class PlayerMovement : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 200f;

    [Header("Dodge Settings")]
    [SerializeField] private float dodgeForce = 15f;
    [SerializeField] private float dodgeDuration = 0.2f;
    [SerializeField] private float dodgeCooldown = 1.5f;
    [SerializeField] private AnimationCurve dodgeFalloffCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("Components")]
    [SerializeField] private Transform gunTransform;
    private SpriteRenderer characterRenderer;

    private Vector2 movementInput;
    private Vector2 mousePosition;
    private Camera mainCamera;
    private Rigidbody2D rb;
    private PlayerNetworkController networkController;

    private bool isDodging = false;
    private float lastDodgeTime = -10f;
    private Coroutine dodgeCoroutine;

    private bool wasMovingLastFrame = false;

    const float DODGE_INPUT_THRESHOLD = 0.1f;

    void Start()
    {
        mainCamera = Camera.main;
        rb = GetComponent<Rigidbody2D>();
        networkController = GetComponent<PlayerNetworkController>();

        if (gunTransform == null)
        {
            gunTransform = transform.Find("Gun");
        }

        if (networkController != null)
        {
            characterRenderer = networkController.GetCharacterSpriteRenderer();
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        if (!photonView.IsMine)
        {
            rb.isKinematic = true;
            Debug.Log($"🎮 Player {photonView.Owner.NickName} - Remote player, input disabled");
        }
        else
        {
            Debug.Log($"🎮 Player {PhotonNetwork.LocalPlayer.NickName} - Local player, input enabled");
        }
    }

    void Update()
    {
        if (photonView.IsMine)
        {
            HandleInput();
            HandleRotation();
            HandleDodgeInput();
            HandleFootsteps();
        }
    }

    void FixedUpdate()
    {
        if (photonView.IsMine && !isDodging)
        {
            HandleMovement();
        }
    }

    void OnDestroy()
    {
        if (photonView.IsMine && AudioManager.Instance != null)
        {
            AudioManager.Instance.StopFootsteps();
        }
    }

    private void HandleInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        movementInput = new Vector2(horizontal, vertical).normalized;

        mousePosition = mainCamera.ScreenToWorldPoint(Input.mousePosition);
    }

    private void HandleFootsteps()
    {
        if (AudioManager.Instance == null) return;

        bool isMoving = movementInput.magnitude > 0.1f && !isDodging;

        if (isMoving && !wasMovingLastFrame)
        {
            AudioManager.Instance.PlayFootsteps();
        }
        else if (!isMoving && wasMovingLastFrame)
        {
            AudioManager.Instance.StopFootsteps();
        }

        wasMovingLastFrame = isMoving;
    }

    private void HandleDodgeInput()
    {
        if (Input.GetKeyDown(KeyCode.Space) && CanDodge())
        {
            Vector2 dodgeDirection = GetDodgeDirection();
            if (dodgeDirection.magnitude > DODGE_INPUT_THRESHOLD)
            {
                photonView.RPC("PerformDodge", RpcTarget.All, dodgeDirection.x, dodgeDirection.y);
            }
        }
    }

    private bool CanDodge()
    {
        return !isDodging && (Time.time - lastDodgeTime) >= dodgeCooldown;
    }

    private Vector2 GetDodgeDirection()
    {
        if (movementInput.magnitude > DODGE_INPUT_THRESHOLD)
        {
            return movementInput.normalized;
        }
        else
        {
            Vector2 mouseDirection = (mousePosition - (Vector2)transform.position).normalized;
            return mouseDirection;
        }
    }

    [PunRPC]
    private void PerformDodge(float dirX, float dirY)
    {
        if (isDodging) return;

        Vector2 dodgeDirection = new Vector2(dirX, dirY).normalized;
        lastDodgeTime = Time.time;

        AudioManager.Instance.PlayDashSFX();

        if (photonView.IsMine)
        {
            AudioManager.Instance.StopFootsteps();
        }

        if (dodgeCoroutine != null)
        {
            StopCoroutine(dodgeCoroutine);
        }

        dodgeCoroutine = StartCoroutine(DodgeCoroutine(dodgeDirection));

        if (photonView.IsMine)
        {
            Debug.Log($"⚡ {PhotonNetwork.LocalPlayer.NickName} performed dodge in direction {dodgeDirection}");
        }
    }

    private IEnumerator DodgeCoroutine(Vector2 direction)
    {
        isDodging = true;
        float elapsedTime = 0f;

        Color originalColor = GetOriginalPlayerColor();

        if (characterRenderer != null)
        {
            characterRenderer.color = Color.yellow;
        }

        while (elapsedTime < dodgeDuration)
        {
            float normalizedTime = elapsedTime / dodgeDuration;
            float forceMultiplier = dodgeFalloffCurve.Evaluate(normalizedTime);

            Vector2 currentForce = direction * dodgeForce * forceMultiplier;
            rb.velocity = currentForce;

            elapsedTime += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        isDodging = false;

        if (characterRenderer != null)
        {
            characterRenderer.color = originalColor;
        }

        rb.velocity = Vector2.zero;
    }

    private Color GetOriginalPlayerColor()
    {
        if (networkController != null && networkController.HasColorBeenApplied())
        {
            return networkController.GetCurrentAvatarColor();
        }

        if (characterRenderer != null)
        {
            return characterRenderer.color;
        }

        return Color.white;
    }


    private void HandleMovement()
    {
        if (movementInput.magnitude > 0)
        {
            Vector2 movement = movementInput * moveSpeed;
            rb.velocity = movement;
        }
        else
        {
            rb.velocity = Vector2.zero;
        }
    }

    private void HandleRotation()
    {
        Vector2 direction = mousePosition - (Vector2)transform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        float targetAngle = angle - 90f;
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0, 0, targetAngle), rotationSpeed * Time.deltaTime);
    }

    public float GetDodgeCooldownRemaining()
    {
        return Mathf.Max(0f, dodgeCooldown - (Time.time - lastDodgeTime));
    }

    public bool IsDodging()
    {
        return isDodging;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
    }
}

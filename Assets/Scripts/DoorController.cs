using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class DoorController : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Auto-Close Gravity Settings")]
    [SerializeField] private Transform gravityPoint;
    [SerializeField] private float pullStrength = 5f;
    [SerializeField] private Vector2 pullDirection = Vector2.down;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip doorSound;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private HingeJoint2D hinge_Joint;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        hinge_Joint = GetComponent<HingeJoint2D>();

        if (hinge_Joint == null)
        {
            Debug.LogError("🚪 HingeJoint2D not found on door!");
        }

        if (gravityPoint == null)
        {
            Debug.LogError("🚪 Gravity point not assigned! Please assign an empty child GameObject.");
        }

        Debug.Log($"🚪 Door initialized with gravity pull system");
    }

    void FixedUpdate()
    {
        if (photonView != null && !photonView.IsMine && PhotonNetwork.IsConnected)
        {
            return;
        }

        ApplyClosingForce();
    }

    private void ApplyClosingForce()
    {
        if (gravityPoint == null || rb == null) return;

        Vector2 forcePosition = gravityPoint.position;
        Vector2 force = pullDirection.normalized * pullStrength;

        rb.AddForceAtPosition(force, forcePosition, ForceMode2D.Force);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            bool isMultiplayer = PhotonNetwork.IsConnected;
            bool isMine = photonView == null || photonView.IsMine;

            if (!isMultiplayer || isMine)
            {
                PlaySound();
            }
        }
    }

    private void PlaySound()
    {
        if (doorSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(doorSound);
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(rb.rotation);
            stream.SendNext(rb.angularVelocity);
        }
        else
        {
            float networkRotation = (float)stream.ReceiveNext();
            float networkAngularVelocity = (float)stream.ReceiveNext();

            rb.rotation = Mathf.LerpAngle(rb.rotation, networkRotation, Time.fixedDeltaTime * 10f);
            rb.angularVelocity = networkAngularVelocity;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (gravityPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(gravityPoint.position, 0.15f);

            Gizmos.color = Color.yellow;
            Vector2 forceDir = pullDirection.normalized * 0.5f;
            Gizmos.DrawLine(gravityPoint.position, (Vector2)gravityPoint.position + forceDir);
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
    }
}

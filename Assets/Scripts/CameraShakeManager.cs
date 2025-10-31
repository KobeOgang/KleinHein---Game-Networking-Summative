using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class CameraShakeManager : MonoBehaviour
{
    public static CameraShakeManager Instance { get; private set; }

    [Header("Shake Settings")]
    [SerializeField] private float defaultShakeForce = 1f;
    [SerializeField] private Vector3 defaultVelocity = new Vector3(0f, -1f, 0f);

    private CinemachineImpulseSource impulseSource;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        impulseSource = GetComponent<CinemachineImpulseSource>();
        if (impulseSource == null)
        {
            impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
        }
    }

    public void ShakeCamera(float force)
    {
        ShakeCamera(force, defaultVelocity);
    }

    public void ShakeCamera(float force, Vector3 velocity)
    {
        if (impulseSource != null)
        {
            impulseSource.GenerateImpulse(velocity.normalized * force);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MiniHealthBarRotationFix : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 1.2f, 0);
    [SerializeField] private bool faceCamera = true;

    private Camera mainCamera;
    private Transform playerTransform;

    void Start()
    {
        mainCamera = Camera.main;
        playerTransform = transform.parent; 

        if (playerTransform == null)
        {
            Debug.LogError("MiniHealthBarRotationFix: No parent transform found!");
        }
    }

    void LateUpdate()
    {
        if (playerTransform == null) return;

        transform.position = playerTransform.position + worldOffset;

        if (faceCamera && mainCamera != null)
        {
            transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward,
                           mainCamera.transform.rotation * Vector3.up);
        }
        else
        {
            transform.rotation = Quaternion.identity;
        }
    }
}

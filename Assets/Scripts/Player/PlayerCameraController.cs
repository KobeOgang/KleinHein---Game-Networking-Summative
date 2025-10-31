using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Cinemachine;

public class PlayerCameraController : MonoBehaviourPunCallbacks
{
    private PhotonView photon_View;
    private CinemachineVirtualCamera virtualCamera;

    void Start()
    {
        photon_View = GetComponentInParent<PhotonView>();

        if (photon_View == null)
        {
            Debug.LogError("PlayerCameraController requires a PhotonView on the player!");
            enabled = false;
            return;
        }

        if (photon_View.IsMine)
        {
            SetupCamera();
        }
        else
        {
            enabled = false;
        }
    }

    private void SetupCamera()
    {
        virtualCamera = FindObjectOfType<CinemachineVirtualCamera>(true);

        if (virtualCamera != null)
        {
            virtualCamera.gameObject.SetActive(true);
            virtualCamera.Follow = transform.parent;
            virtualCamera.Priority = 10;
            Debug.Log($"✅ Cinemachine following {photon_View.Owner.NickName}");
        }
        else
        {
            Debug.LogError("❌ No CinemachineVirtualCamera found in scene!");
        }
    }

    public void SetCameraSize(float size)
    {
        if (virtualCamera != null)
        {
            virtualCamera.m_Lens.OrthographicSize = size;
        }
    }

    void OnDestroy()
    {
        if (photon_View != null && photon_View.IsMine && virtualCamera != null)
        {
            virtualCamera.gameObject.SetActive(false);
        }
    }
}

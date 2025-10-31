using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class PlayerNetworkController : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Character Renderer")]
    [SerializeField] private SpriteRenderer characterRenderer;

    private Color baseColor;
    private bool hasInitialized = false;

    void Start()
    {
        if (characterRenderer != null)
        {
            baseColor = characterRenderer.color;
            hasInitialized = true;
            Debug.Log($"Initialized base color: {baseColor}");
        }
        else
        {
            Debug.LogWarning("Character SpriteRenderer not assigned! Please assign it in the inspector.");
        }
    }

    public Color GetCurrentAvatarColor()
    {
        if (characterRenderer != null)
        {
            return hasInitialized ? baseColor : characterRenderer.color;
        }
        return Color.white;
    }

    public void UpdateBaseColor(Color newColor)
    {
        baseColor = newColor;
        if (characterRenderer != null)
        {
            characterRenderer.color = newColor;
        }
    }

    public bool HasColorBeenApplied()
    {
        return hasInitialized;
    }

    public SpriteRenderer GetCharacterSpriteRenderer()
    {
        return characterRenderer;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
    }
}

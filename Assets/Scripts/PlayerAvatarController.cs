using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;

public class PlayerAvatarController : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Avatar System")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private Button leftArrowButton;
    [SerializeField] private Button rightArrowButton;
    [SerializeField] private TextMeshProUGUI playerNameText;

    [Header("Avatar Sprites")]
    [SerializeField] private Sprite[] avatarSprites;

    [Header("Host Indicator")]
    [SerializeField] private GameObject crownIcon;

    private int currentAvatarIndex = 0;
    private Photon.Realtime.Player targetPlayer;
    private bool isHost = false;
    private Color hostColor = Color.yellow;
    private Color normalColor = Color.white;

    void Start()
    {
        leftArrowButton.onClick.AddListener(PreviousAvatar);
        rightArrowButton.onClick.AddListener(NextAvatar);
    }

    public void Initialize(Photon.Realtime.Player player, bool isHostPlayer = false, Color hostTextColor = default, Color normalTextColor = default)
    {
        targetPlayer = player;
        isHost = isHostPlayer;

        hostColor = hostTextColor != default ? hostTextColor : Color.yellow;
        normalColor = normalTextColor != default ? normalTextColor : Color.white;

        bool isLocalPlayer = player != null && player.IsLocal;
        leftArrowButton.interactable = isLocalPlayer;
        rightArrowButton.interactable = isLocalPlayer;

        if (player.CustomProperties.TryGetValue("avatarIndex", out object avatarIndexObj))
        {
            currentAvatarIndex = (int)avatarIndexObj;
        }
        else
        {
            currentAvatarIndex = 0;
        }

        UpdateAvatarDisplay();
        UpdatePlayerNameDisplay();
        UpdateCrownVisibility();
    }

    public void Initialize(Photon.Realtime.Player player)
    {
        Initialize(player, player.IsMasterClient, Color.yellow, Color.white);
    }

    private void UpdatePlayerNameDisplay()
    {
        if (playerNameText != null && targetPlayer != null)
        {
            string displayName = targetPlayer.NickName;

            if (isHost)
            {
                displayName += " (Host)";
                playerNameText.color = hostColor;
            }
            else
            {
                playerNameText.color = normalColor;
            }

            playerNameText.text = displayName;
        }
    }

    private void UpdateCrownVisibility()
    {
        if (crownIcon != null)
        {
            crownIcon.SetActive(isHost);
        }
    }

    private void PreviousAvatar()
    {
        if (!targetPlayer.IsLocal) return;

        currentAvatarIndex--;
        if (currentAvatarIndex < 0)
            currentAvatarIndex = avatarSprites.Length - 1;

        UpdateAvatarAndSync();
    }

    private void NextAvatar()
    {
        if (!targetPlayer.IsLocal) return;

        currentAvatarIndex++;
        if (currentAvatarIndex >= avatarSprites.Length)
            currentAvatarIndex = 0;

        UpdateAvatarAndSync();
    }

    private void UpdateAvatarAndSync()
    {
        UpdateAvatarDisplay();

        var props = new ExitGames.Client.Photon.Hashtable();
        props["avatarIndex"] = currentAvatarIndex;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    private void UpdateAvatarDisplay()
    {
        if (avatarSprites != null && avatarSprites.Length > 0 && currentAvatarIndex >= 0 && currentAvatarIndex < avatarSprites.Length)
        {
            avatarImage.sprite = avatarSprites[currentAvatarIndex];
        }
    }

    public override void OnPlayerPropertiesUpdate(Photon.Realtime.Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (this.targetPlayer == targetPlayer && changedProps.ContainsKey("avatarIndex"))
        {
            if (changedProps.TryGetValue("avatarIndex", out object newAvatarIndexObj))
            {
                currentAvatarIndex = (int)newAvatarIndexObj;
                UpdateAvatarDisplay();

                Debug.Log($"Updated avatar for {targetPlayer.NickName} to index {currentAvatarIndex}");
            }
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI; 
using TMPro;          
using Photon.Pun;     
using Photon.Realtime;
using UnityEngine.SceneManagement;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    [Header("UI Panels")]
    [SerializeField] private GameObject connectPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject roomPanel;

    [Header("Connect Panel")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button connectButton;

    [Header("Main Menu Panel")]
    [SerializeField] private Button joinHostButton;
    [SerializeField] private Button quitButton;

    [Header("Lobby Panel")]
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Transform roomListContent;
    [SerializeField] private GameObject roomItemPrefab;

    [Header("Room Panel")]
    [SerializeField] private Button leaveRoomButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Transform playerListContent;
    [SerializeField] private GameObject playerItemPrefab;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button cancelStartButton;

    [Header("Voting Settings")]
    [SerializeField] private float votingThreshold = 0.6f;
    [SerializeField] private TMP_Text votingStatusText;

    [Header("Host Display Settings")]
    [SerializeField] private Color hostTextColor = Color.yellow;
    [SerializeField] private Color normalTextColor = Color.white;

    [Header("Game Settings")]
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private float countdownTime = 3f;

    private List<RoomInfo> cachedRoomList = new List<RoomInfo>();
    private Dictionary<Player, GameObject> playerListItems = new Dictionary<Player, GameObject>();
    private Dictionary<int, bool> playerVotes = new Dictionary<int, bool>();
    private bool isVotingActive = false;

    void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        connectButton.onClick.AddListener(ConnectToPhoton);
        joinHostButton.onClick.AddListener(GoToLobby);
        quitButton.onClick.AddListener(QuitApplication);
        createRoomButton.onClick.AddListener(CreateRoom);
        leaveRoomButton.onClick.AddListener(LeaveRoom);
        playButton.onClick.AddListener(StartGame);
        cancelStartButton.onClick.AddListener(ToggleVote);

        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

        if (cancelStartButton != null)
            cancelStartButton.gameObject.SetActive(false);

        if (votingStatusText != null)
            votingStatusText.gameObject.SetActive(false);

        CheckCurrentConnectionState();
    }

    private void CheckCurrentConnectionState()
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            Debug.Log($"Already in room '{PhotonNetwork.CurrentRoom.Name}', showing room panel");

            connectPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
            lobbyPanel.SetActive(false);
            roomPanel.SetActive(true);

            UpdateRoomInfo();
            UpdatePlayerList();
        }
        else if (PhotonNetwork.IsConnected && PhotonNetwork.InLobby)
        {
            Debug.Log("Already connected and in lobby, showing lobby panel");

            connectPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
            lobbyPanel.SetActive(true);
            roomPanel.SetActive(false);
        }
        else if (PhotonNetwork.IsConnected)
        {
            Debug.Log("Connected to Photon, showing main menu");

            connectPanel.SetActive(false);
            mainMenuPanel.SetActive(true);
            lobbyPanel.SetActive(false);
            roomPanel.SetActive(false);
        }
        else
        {
            Debug.Log("Not connected, showing connect panel");

            connectPanel.SetActive(true);
            mainMenuPanel.SetActive(false);
            lobbyPanel.SetActive(false);
            roomPanel.SetActive(false);
        }
    }

    void Update()
    {
        if (playButton != null)
        {
            playButton.gameObject.SetActive(PhotonNetwork.IsMasterClient && PhotonNetwork.InRoom);
        }

        if (!PhotonNetwork.IsConnected && !connectPanel.activeSelf)
        {
            Debug.Log("🚨 Lost connection, returning to connect panel");
            CheckCurrentConnectionState();
        }
    }

    public override void OnPlayerPropertiesUpdate(Photon.Realtime.Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey("avatarIndex"))
        {
            Debug.Log($"Player {targetPlayer.NickName} changed avatar to index {changedProps["avatarIndex"]}");
        }
    }

    private void ConnectToPhoton()
    {
        if (string.IsNullOrEmpty(playerNameInput.text))
        {
            Debug.LogError("Player Name is missing!");
            return;
        }

        PhotonNetwork.NickName = playerNameInput.text;

        connectPanel.SetActive(false);
        mainMenuPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        roomPanel.SetActive(false);

        Debug.Log($"Connecting to Photon as {PhotonNetwork.NickName}...");

        PhotonNetwork.ConnectUsingSettings();
    }

    private void GoToLobby()
    {
        if (!PhotonNetwork.IsConnected)
        {
            Debug.LogWarning("Not connected to Photon! Cannot go to lobby.");
            return;
        }

        Debug.Log("Joining Photon lobby...");
        PhotonNetwork.JoinLobby();
    }

    private void QuitApplication()
    {
        Debug.Log("Quitting application...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void StartGame()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        photonView.RPC("InitializeVoting", RpcTarget.All);
    }

    [PunRPC]
    private void StartCountdown()
    {
        StartCoroutine(CountdownCoroutine());
    }

    private void VoteToStart()
    {
        if (!isVotingActive) return;
        photonView.RPC("RegisterVote", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, true);
    }

    private void VoteToCancel()
    {
        if (!isVotingActive) return;
        photonView.RPC("RegisterVote", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, false);
    }

    [PunRPC]
    private void RegisterVote(int actorNumber, bool wantsToStart)
    {
        playerVotes[actorNumber] = wantsToStart;
        UpdateVotingDisplay();

        Debug.Log($"Player {actorNumber} voted: {(wantsToStart ? "START" : "CANCEL")}");
    }

    private void ToggleVote()
    {
        if (!isVotingActive) return;

        bool currentVote = false;
        bool hasVoted = playerVotes.ContainsKey(PhotonNetwork.LocalPlayer.ActorNumber);

        if (hasVoted)
        {
            currentVote = playerVotes[PhotonNetwork.LocalPlayer.ActorNumber];
        }

        bool newVote = !hasVoted || !currentVote;

        photonView.RPC("RegisterVote", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, newVote);
    }

    private void UpdateVotingDisplay()
    {
        if (votingStatusText == null) return;

        int totalPlayers = PhotonNetwork.CurrentRoom.PlayerCount;
        int votesToStart = 0;
        int votesToCancel = 0;
        int totalVotes = 0;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (playerVotes.ContainsKey(player.ActorNumber))
            {
                totalVotes++;
                if (playerVotes[player.ActorNumber])
                    votesToStart++;
                else
                    votesToCancel++;
            }
        }

        int requiredVotes = Mathf.CeilToInt(totalPlayers * votingThreshold);
        votingStatusText.text = $"Votes to start: {votesToStart}/{requiredVotes}\nVotes to cancel: {votesToCancel}";

        if (cancelStartButton != null)
        {
            bool hasVoted = playerVotes.ContainsKey(PhotonNetwork.LocalPlayer.ActorNumber);
            TMP_Text buttonText = cancelStartButton.GetComponentInChildren<TMP_Text>();

            if (hasVoted)
            {
                bool localVote = playerVotes[PhotonNetwork.LocalPlayer.ActorNumber];
                buttonText.text = localVote ? "Cancel Start" : "Vote to Start";
            }
            else
            {
                buttonText.text = "Vote to Start";
            }
        }
    }

    private bool ShouldStartGame()
    {
        int totalPlayers = PhotonNetwork.CurrentRoom.PlayerCount;
        int requiredVotes = Mathf.CeilToInt(totalPlayers * votingThreshold);
        int votesToStart = 0;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (playerVotes.ContainsKey(player.ActorNumber) && playerVotes[player.ActorNumber])
            {
                votesToStart++;
            }
        }

        return votesToStart >= requiredVotes;
    }

    private IEnumerator CountdownCoroutine()
    {
        if (countdownText != null)
            countdownText.gameObject.SetActive(true);

        float timeLeft = countdownTime;

        while (timeLeft > 0)
        {
            bool shouldStart = ShouldStartGame();

            if (countdownText != null)
            {
                if (shouldStart)
                {
                    countdownText.text = $"Game starting in {Mathf.Ceil(timeLeft)}...";
                }
                else
                {
                    countdownText.text = $"Waiting for votes... {Mathf.Ceil(timeLeft)}";
                }
            }

            yield return new WaitForSeconds(1f);
            timeLeft--;

            if (timeLeft <= 0 && !shouldStart)
            {
                CancelGameStart();
                yield break;
            }
        }

        if (ShouldStartGame())
        {
            if (countdownText != null)
                countdownText.text = "Starting Game!";

            yield return new WaitForSeconds(0.5f);

            if (PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.LoadLevel(gameSceneName);
            }
        }
        else
        {
            CancelGameStart();
        }
    }

    private void CancelGameStart()
    {
        isVotingActive = false;
        playerVotes.Clear();

        if (countdownText != null)
        {
            countdownText.text = "Game start cancelled - not enough votes";
            countdownText.gameObject.SetActive(true);
        }

        if (cancelStartButton != null)
            cancelStartButton.gameObject.SetActive(false);
        if (votingStatusText != null)
            votingStatusText.gameObject.SetActive(false);

        StartCoroutine(HideCountdownAfterDelay(3f));
    }

    private IEnumerator HideCountdownAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
    }

    [PunRPC]
    private void InitializeVoting()
    {
        playerVotes.Clear();
        isVotingActive = true;

        if (cancelStartButton != null)
            cancelStartButton.gameObject.SetActive(true);
        if (votingStatusText != null)
            votingStatusText.gameObject.SetActive(true);

        if (PhotonNetwork.IsMasterClient)
        {
            photonView.RPC("RegisterVote", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, true);
        }

        UpdateVotingDisplay();
        StartCoroutine(CountdownCoroutine());
    }

    private void CreateRoom()
    {
        if (string.IsNullOrEmpty(roomNameInput.text))
        {
            Debug.LogError("Room Name is missing!");
            return;
        }

        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = 4;

        Debug.Log($"Creating room: {roomNameInput.text}");
        PhotonNetwork.CreateRoom(roomNameInput.text, roomOptions);
    }

    private void JoinRoom(string roomName)
    {
        Debug.Log($"Joining room: {roomName}");
        PhotonNetwork.JoinRoom(roomName);
    }

    private void LeaveRoom()
    {
        Debug.Log("Leaving room...");
        PhotonNetwork.LeaveRoom();
    }

    private void UpdatePlayerList()
    {
        foreach (GameObject item in playerListItems.Values)
        {
            Destroy(item);
        }
        playerListItems.Clear();

        if (PhotonNetwork.CurrentRoom == null)
        {
            return;
        }

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            GameObject playerItem = Instantiate(playerItemPrefab, playerListContent);

            PlayerAvatarController avatarController = playerItem.GetComponent<PlayerAvatarController>();
            if (avatarController != null)
            {
                bool isHost = player.IsMasterClient;
                avatarController.Initialize(player, isHost, hostTextColor, normalTextColor);
            }

            playerListItems.Add(player, playerItem);
        }

        UpdatePlayerCountDisplay();
    }

    private void UpdateRoomNameDisplay()
    {
        if (roomNameText != null && PhotonNetwork.CurrentRoom != null)
        {
            roomNameText.text = $"{PhotonNetwork.CurrentRoom.Name}";
        }
    }

    private void UpdatePlayerCountDisplay()
    {
        if (playerCountText != null && PhotonNetwork.CurrentRoom != null)
        {
            int currentPlayers = PhotonNetwork.CurrentRoom.PlayerCount;
            int maxPlayers = PhotonNetwork.CurrentRoom.MaxPlayers;

            playerCountText.text = $"{currentPlayers}/{maxPlayers} players";
        }
    }

    private void UpdateRoomInfo()
    {
        UpdateRoomNameDisplay();
        UpdatePlayerCountDisplay();
    }

    #region PUN Callbacks

    public override void OnConnectedToMaster()
    {
        Debug.Log("Successfully connected to Master Server!");

        connectPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        lobbyPanel.SetActive(false);
        roomPanel.SetActive(false);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuBGM();
        }
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("Successfully joined the Lobby!");

        connectPanel.SetActive(false);
        mainMenuPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        roomPanel.SetActive(false);
    }

    public override void OnJoinedRoom()
    {
        Debug.Log($"Successfully joined room: {PhotonNetwork.CurrentRoom.Name}");

        connectPanel.SetActive(false);
        mainMenuPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        roomPanel.SetActive(true);

        UpdateRoomInfo();
        UpdatePlayerList();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"{newPlayer.NickName} joined the room.");

        UpdatePlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"{otherPlayer.NickName} left the room.");

        if (isVotingActive && playerVotes.ContainsKey(otherPlayer.ActorNumber))
        {
            playerVotes.Remove(otherPlayer.ActorNumber);
            UpdateVotingDisplay();
        }

        UpdatePlayerList();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"Master client switched to: {newMasterClient.NickName}");
        UpdatePlayerList();
    }

    public override void OnLeftRoom()
    {
        Debug.Log("Successfully left the room.");

        connectPanel.SetActive(false);
        mainMenuPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        roomPanel.SetActive(false);

        foreach (GameObject item in playerListItems.Values)
        {
            Destroy(item);
        }
        playerListItems.Clear();
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"Create Room Failed: {message} (Code: {returnCode})");
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        Debug.Log("Room list updated.");

        foreach (RoomInfo room in roomList)
        {
            if (room.RemovedFromList)
            {
                cachedRoomList.RemoveAll(x => x.Name == room.Name);
            }
            else
            {
                int index = cachedRoomList.FindIndex(x => x.Name == room.Name);
                if (index != -1)
                {
                    cachedRoomList[index] = room;
                }
                else
                {
                    cachedRoomList.Add(room);
                }
            }
        }

        UpdateRoomListUI();
    }

    private void UpdateRoomListUI()
    {
        foreach (Transform child in roomListContent)
        {
            Destroy(child.gameObject);
        }

        foreach (RoomInfo room in cachedRoomList)
        {
            if (room.PlayerCount == 0 || !room.IsVisible)
            {
                continue;
            }

            GameObject roomItem = Instantiate(roomItemPrefab, roomListContent);

            TMP_Text roomText = roomItem.GetComponentInChildren<TMP_Text>();
            roomText.text = $"{room.Name} ({room.PlayerCount}/{room.MaxPlayers})";

            Button roomButton = roomItem.GetComponent<Button>();
            roomButton.onClick.AddListener(() => JoinRoom(room.Name));
        }
    }

    #endregion
}

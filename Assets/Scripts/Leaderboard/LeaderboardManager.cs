using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;

public class LeaderboardManager : MonoBehaviourPunCallbacks
{
    [Header("Leaderboard Settings")]
    [SerializeField] private GameObject leaderboardEntryPrefab;
    [SerializeField] private Transform leaderboardContent;
    [SerializeField] private float updateInterval = 1f;

    private static LeaderboardManager instance;
    private List<GameObject> activeEntries = new List<GameObject>();
    private float lastUpdateTime = 0f;

    public static LeaderboardManager Instance => instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        UpdateLeaderboard();
    }

    void Update()
    {
        if (Time.time - lastUpdateTime >= updateInterval)
        {
            UpdateLeaderboard();
            lastUpdateTime = Time.time;
        }
    }

    public void UpdateLeaderboard()
    {
        ClearLeaderboard();

        List<PlayerData> playerDataList = new List<PlayerData>();

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            int kills = PlayerStats.GetKills(player);
            playerDataList.Add(new PlayerData { Player = player, Kills = kills });
        }

        playerDataList = playerDataList.OrderByDescending(p => p.Kills).ToList();

        foreach (PlayerData data in playerDataList)
        {
            GameObject entryObj = Instantiate(leaderboardEntryPrefab, leaderboardContent);
            LeaderboardEntry entry = entryObj.GetComponent<LeaderboardEntry>();

            if (entry != null)
            {
                entry.Setup(data.Player.NickName, data.Kills);
            }

            activeEntries.Add(entryObj);
        }
    }

    private void ClearLeaderboard()
    {
        foreach (GameObject entry in activeEntries)
        {
            Destroy(entry);
        }
        activeEntries.Clear();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        UpdateLeaderboard();
    }

    private class PlayerData
    {
        public Player Player;
        public int Kills;
    }
}

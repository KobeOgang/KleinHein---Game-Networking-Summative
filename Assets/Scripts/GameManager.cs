using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Spawn Settings")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject playerPrefab;

    [Header("Avatar Colors")]
    [SerializeField]
    private string[] characterPrefabNames = new string[]
    {
        "BlueCharacterPlayer",
        "RedCharacterPlayer",
        "GreenCharacterPlayer",
        "GrayCharacterPlayer"
    };

    private static List<int> globalUsedSpawnPoints = new List<int>();
    private static GameManager instance;

    public static GameManager Instance => instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            Debug.Log("✅ GameManager instance created");
        }
        else
        {
            Debug.Log("❌ Duplicate GameManager found, destroying");
            Destroy(gameObject);
        }
    }

    void Start()
    {
        Debug.Log("🚀 GameManager Start() called");

        if (photonView == null)
        {
            Debug.LogError("❌ GameManager is missing PhotonView component!");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.Log("🔍 spawnPoints not assigned, trying to find them...");
            FindSpawnPoints();
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("❌ No spawn points found!");
            return;
        }

        Debug.Log($"✅ Found {spawnPoints.Length} spawn points");
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] != null)
            {
                Debug.Log($"  Spawn {i}: {spawnPoints[i].name} at {spawnPoints[i].position}");
            }
        }

        StartCoroutine(SpawnPlayerDelayed());
    }

    private IEnumerator SpawnPlayerDelayed()
    {
        yield return new WaitForSeconds(0.1f);
        SpawnPlayer();
    }

    private void FindSpawnPoints()
    {
        GameObject spawnParent = GameObject.Find("SpawnPoints");
        if (spawnParent != null)
        {
            Debug.Log($"✅ Found SpawnPoints with {spawnParent.transform.childCount} children");

            spawnPoints = new Transform[spawnParent.transform.childCount];
            for (int i = 0; i < spawnParent.transform.childCount; i++)
            {
                spawnPoints[i] = spawnParent.transform.GetChild(i);
            }
        }
        else
        {
            Debug.LogError("❌ SpawnPoints GameObject not found in scene!");
        }
    }

    private void SpawnPlayer()
    {
        Debug.Log("👤 Attempting to spawn player...");

        int spawnIndex = GetNextSpawnIndex();
        Vector3 spawnPosition = spawnPoints[spawnIndex].position;

        int avatarIndex = 0;
        if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue("avatarIndex", out object avatarIndexObj))
        {
            avatarIndex = (int)avatarIndexObj;
        }

        string prefabName = GetCharacterPrefabName(avatarIndex);

        Debug.Log($"📍 Player {PhotonNetwork.LocalPlayer.NickName} spawning {prefabName} at spawn point {spawnIndex}");

        GameObject player = PhotonNetwork.Instantiate(prefabName, spawnPosition, Quaternion.identity);
        Debug.Log($"✅ Player spawned: {player.name}");

        photonView.RPC("ReserveSpawnPoint", RpcTarget.All, spawnIndex);
    }

    private string GetCharacterPrefabName(int avatarIndex)
    {
        if (avatarIndex >= 0 && avatarIndex < characterPrefabNames.Length)
        {
            return characterPrefabNames[avatarIndex];
        }
        return characterPrefabNames[0];
    }

    private int GetNextSpawnIndex()
    {
        int playerCount = PhotonNetwork.PlayerList.Length;
        int spawnIndex = (playerCount - 1) % spawnPoints.Length;

        while (globalUsedSpawnPoints.Contains(spawnIndex))
        {
            spawnIndex = (spawnIndex + 1) % spawnPoints.Length;
        }

        Debug.Log($"📍 Selected spawn index {spawnIndex} for player {PhotonNetwork.LocalPlayer.NickName}");
        return spawnIndex;
    }

    [PunRPC]
    private void ReserveSpawnPoint(int spawnIndex)
    {
        if (!globalUsedSpawnPoints.Contains(spawnIndex))
        {
            globalUsedSpawnPoints.Add(spawnIndex);
            Debug.Log($"📍 Reserved spawn point {spawnIndex}. Total used: {globalUsedSpawnPoints.Count}");
        }
    }

    public Vector3 GetRandomSpawnPosition()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("❌ No spawn points available!");
            return Vector3.zero;
        }

        int randomIndex = Random.Range(0, spawnPoints.Length);
        return spawnPoints[randomIndex].position;
    }

    public void OnPlayerEliminated(Player eliminatedPlayer)
    {
        Debug.Log($"Player {eliminatedPlayer.NickName} was eliminated (no longer used in new system)");
    }
}

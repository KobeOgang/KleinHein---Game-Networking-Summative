using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class PowerUpSpawner : MonoBehaviourPunCallbacks
{
    [Header("Spawner Settings")]
    [SerializeField] private float initialSpawnDelay = 5f;
    [SerializeField] private float respawnDelay = 15f;
    [SerializeField] private GameObject powerUpPrefab;

    private bool hasPowerUp = false;
    private bool isWaitingToSpawn = false;
    private GameObject currentPowerUp;

    void Start()
    {
        Debug.Log($"🔧 PowerUpSpawner Start() called at {transform.position}");
        Debug.Log($"🔧 IsMasterClient: {PhotonNetwork.IsMasterClient}");
        Debug.Log($"🔧 PowerUp Prefab assigned: {powerUpPrefab != null}");

        if (powerUpPrefab != null)
        {
            Debug.Log($"🔧 Prefab name: {powerUpPrefab.name}");
        }

        // Only master client manages spawning
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.Log($"🔧 Not master client, skipping spawner initialization");
            return;
        }

        // Start with no power-ups and begin the initial spawn timer
        StartCoroutine(InitialSpawnDelay());
    }

    private IEnumerator InitialSpawnDelay()
    {
        isWaitingToSpawn = true;
        Debug.Log($"⏰ Power-up will spawn in {initialSpawnDelay} seconds at {transform.position}");

        yield return new WaitForSeconds(initialSpawnDelay);

        isWaitingToSpawn = false; 

        if (PhotonNetwork.IsMasterClient)
        {
            SpawnPowerUp();
        }
    }

    void SpawnPowerUp()
    {
        Debug.Log($"🔍 SpawnPowerUp called - hasPowerUp: {hasPowerUp}, isWaitingToSpawn: {isWaitingToSpawn}, prefab null: {powerUpPrefab == null}");

        if (hasPowerUp || isWaitingToSpawn || powerUpPrefab == null)
        {
            if (powerUpPrefab == null)
            {
                Debug.LogError($"❌ PowerUp prefab is null on spawner at {transform.position}!");
            }
            if (isWaitingToSpawn)
            {
                Debug.Log($"🔍 Still waiting to spawn, exiting early");
            }
            if (hasPowerUp)
            {
                Debug.Log($"🔍 Already has power-up, exiting early");
            }
            return;
        }

        string prefabName = powerUpPrefab.name;
        Debug.Log($"🔍 Attempting to spawn: {prefabName} at {transform.position}");

        try
        {
            currentPowerUp = PhotonNetwork.Instantiate(prefabName, transform.position, Quaternion.identity);

            if (currentPowerUp != null)
            {
                hasPowerUp = true;

                // Register this spawner with the power-up
                PowerUp powerUpComponent = currentPowerUp.GetComponent<PowerUp>();
                if (powerUpComponent != null)
                {
                    powerUpComponent.SetSpawner(this);
                    Debug.Log($"✅ Successfully spawned {prefabName} and registered spawner");
                }
                else
                {
                    Debug.LogError($"❌ PowerUp component not found on spawned {prefabName}!");
                }
            }
            else
            {
                Debug.LogError($"❌ PhotonNetwork.Instantiate returned null for {prefabName}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Exception while spawning {prefabName}: {e.Message}");
            Debug.LogError($"❌ Make sure {prefabName}.prefab is in a Resources folder!");
        }
    }

    // Called directly by PowerUp without RPC
    public void OnPowerUpPickedUp()
    {
        Debug.Log($"📦 OnPowerUpPickedUp called at {transform.position}");

        // Only master client handles respawning
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.Log($"📦 Not master client, ignoring pickup notification");
            return;
        }

        hasPowerUp = false;
        currentPowerUp = null;

        Debug.Log($"📦 Power-up picked up from spawner at {transform.position}");

        // Start respawn timer
        if (!isWaitingToSpawn)
        {
            StartCoroutine(RespawnAfterDelay());
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        isWaitingToSpawn = true;
        Debug.Log($"⏰ Power-up will respawn in {respawnDelay} seconds at {transform.position}");

        yield return new WaitForSeconds(respawnDelay);

        isWaitingToSpawn = false;

        if (PhotonNetwork.IsMasterClient)
        {
            SpawnPowerUp();
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"🔄 Master client switched. New master: {PhotonNetwork.IsMasterClient}");

        // New master client takes over spawning responsibility
        if (PhotonNetwork.IsMasterClient && !hasPowerUp && !isWaitingToSpawn)
        {
            Debug.Log($"🔄 Taking over spawning responsibility");
            StartCoroutine(RespawnAfterDelay());
        }
    }

    // Visual debug helper
    void OnDrawGizmos()
    {
        Gizmos.color = hasPowerUp ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}

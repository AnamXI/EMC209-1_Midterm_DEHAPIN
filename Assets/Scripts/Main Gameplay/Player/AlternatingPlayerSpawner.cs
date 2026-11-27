using System.Collections;
using Unity.Netcode;
using UnityEngine;
using System;

public class AlternatingPlayerSpawner : NetworkBehaviour
{
    [Header("Prefabs")]
    [Tooltip("Must have a NetworkObject component and be in the NetworkManager's Prefab List")]
    [SerializeField] private GameObject parentPrefab; // player instance prefab (container)

    [SerializeField] private GameObject prefabA; // player 1 prefab
    [SerializeField] private GameObject prefabB; // player 2 prefab

    private NetworkObject spawnedParent; // reference variable for spawned parent
    private int _playerCount = 0; // player count variable

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        GameObject parentInstance = Instantiate(parentPrefab); // instatiates player instance prefab (container)
        spawnedParent = parentInstance.GetComponent<NetworkObject>(); // gets player instance (container) NetworkObject component

        spawnedParent.Spawn(false); 

        spawnedParent.DestroyWithScene = false;

        NetworkManager.Singleton.ConnectionApprovalCallback += ApprovalCheck;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
    }

    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = true;
        response.CreatePlayerObject = false; 
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject == null)
        {
            SpawnPlayerForClient(clientId);
        }
    }

    private void SpawnPlayerForClient(ulong clientId)
    {
        GameObject chosenPrefab = (clientId == 0) ? prefabA : prefabB;

        GameObject playerInstance = Instantiate(chosenPrefab);
        NetworkObject netObj = playerInstance.GetComponent<NetworkObject>();

        netObj.SpawnAsPlayerObject(clientId);

        netObj.DestroyWithScene = false;

        StartCoroutine(ParentNextFrame(netObj));

        _playerCount++;
    }

    private IEnumerator ParentNextFrame(NetworkObject netObj)
    {
        yield return null;

        if (netObj != null && netObj.IsSpawned && spawnedParent != null && spawnedParent.IsSpawned)
        {
            netObj.TrySetParent(spawnedParent, false);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.ConnectionApprovalCallback -= ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
        }
    }
}
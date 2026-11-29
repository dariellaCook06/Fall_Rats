using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LobbySpawnPoint : MonoBehaviour
{
    [Header("PUNTO DE APARICIÓN EN EL LOBBY")]
    public Transform respawnPlayerLobby;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null)
        {
            MovePlayerToLobbySpawn(client.PlayerObject);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        // Al entrar al Lobby, colocar a todos los jugadores conectados en RespawnPlayerLobby
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null)
            {
                MovePlayerToLobbySpawn(client.PlayerObject);
            }
        }
    }

    private void MovePlayerToLobbySpawn(NetworkObject playerNetObj)
    {
        if (respawnPlayerLobby == null || playerNetObj == null)
        {
            return;
        }

        Vector3 targetPos = respawnPlayerLobby.position;
        Quaternion targetRot = respawnPlayerLobby.rotation;

        Rigidbody rb = playerNetObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.position = targetPos;
            rb.rotation = targetRot;
        }

        playerNetObj.transform.SetPositionAndRotation(targetPos, targetRot);
    }
}
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkManager))]
public class LobbyConnectionLimit : MonoBehaviour
{
    public int maxPlayers = 16;

    private NetworkManager networkManager;

    private void Start()
    {
        networkManager = GetComponent<NetworkManager>();
        if (networkManager == null) return;

        networkManager.NetworkConfig.ConnectionApproval = true;
        networkManager.ConnectionApprovalCallback = CheckConnection;
        networkManager.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnDestroy()
    {
        if (networkManager == null) return;

        networkManager.ConnectionApprovalCallback -= CheckConnection;
        networkManager.OnClientConnectedCallback -= OnClientConnected;
    }

    private void CheckConnection(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response)
    {
        bool isServer = request.ClientNetworkId == NetworkManager.ServerClientId;
        int currentCount = networkManager.ConnectedClientsIds.Count;

        if (!isServer && currentCount >= maxPlayers)
        {
            response.Approved = false;
            response.CreatePlayerObject = false;
            return;
        }

        response.Approved = true;
        response.CreatePlayerObject = true;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!networkManager.IsServer || clientId == NetworkManager.ServerClientId) return;

        if (networkManager.ConnectedClientsIds.Count > maxPlayers)
        {
            networkManager.DisconnectClient(clientId);
        }
    }
}
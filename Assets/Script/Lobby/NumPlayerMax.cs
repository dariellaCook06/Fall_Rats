using TMPro;
using Unity.Netcode;
using UnityEngine;

public class NumPlayerMax : NetworkBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI textoJugadores;
    public GameObject botonDisconnect;

    [Header("Máximo de jugadores")]
    public int maxPlayers = 16;

    private readonly NetworkVariable<int> jugadoresConectados = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        if (NetworkManager != null)
        {
            LobbyConnectionLimit limite = NetworkManager.GetComponent<LobbyConnectionLimit>();
            if (limite != null)
            {
                maxPlayers = limite.maxPlayers;
            }
        }

        jugadoresConectados.OnValueChanged += OnCantidadCambiada;

        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback += OnClienteConectado;
            NetworkManager.OnClientDisconnectCallback += OnClienteDesconectado;

            ActualizarCantidad();
        }

        ActualizarTexto(jugadoresConectados.Value);

        if (botonDisconnect != null)
        {
            botonDisconnect.SetActive(true);
        }
    }

    public override void OnNetworkDespawn()
    {
        jugadoresConectados.OnValueChanged -= OnCantidadCambiada;

        if (IsServer && NetworkManager != null)
        {
            NetworkManager.OnClientConnectedCallback -= OnClienteConectado;
            NetworkManager.OnClientDisconnectCallback -= OnClienteDesconectado;
        }

        if (botonDisconnect != null)
        {
            botonDisconnect.SetActive(false);
        }
    }

    private void OnClienteConectado(ulong clientId)
    {
        ActualizarCantidad();
    }

    private void OnClienteDesconectado(ulong clientId)
    {
        ActualizarCantidad();
    }

    private void ActualizarCantidad()
    {
        if (!IsServer || NetworkManager == null)
        {
            return;
        }

        jugadoresConectados.Value = NetworkManager.ConnectedClientsIds.Count;
    }

    private void OnCantidadCambiada(int anterior, int actual)
    {
        ActualizarTexto(actual);
    }

    private void ActualizarTexto(int conectados)
    {
        if (textoJugadores == null)
        {
            return;
        }

        textoJugadores.text = $"Jugadores: {conectados} / {maxPlayers}";
    }
}
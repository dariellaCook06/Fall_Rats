using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ZonePoint : NetworkBehaviour
{
    public NextMinigameLoader nextMinigameLoader;
    public TeleportLost teleportLost;
    public float delayBeforeNextScene = 3f;

    private List<ulong> aliveClients = new List<ulong>();
    private bool roundFinished = false;

    private void Awake()
    {
        // Buscamos el TeleportLost en la escena si no está asignado
        if (teleportLost == null)
        {
            teleportLost = FindFirstObjectByType<TeleportLost>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos el estado de la ronda al spawnear en red
        roundFinished = false;
        aliveClients.Clear();

        if (!IsServer || NetworkManager.Singleton == null)
        {
            return;
        }

        // Guardamos los clientes conectados que tienen objeto de jugador
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.CompareTag("Player"))
            {
                aliveClients.Add(client.ClientId);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos corrutinas y listas al salir de red
        StopAllCoroutines();
        aliveClients.Clear();
        roundFinished = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos en el servidor que la ronda siga activa
        if (!IsServer || !IsSpawned || roundFinished)
        {
            return;
        }

        // Buscamos el PlayerController en el objeto o en sus padres
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.CompareTag("Player"))
        {
            return;
        }

        ulong clientId = player.OwnerClientId;

        // Teletransportamos siempre al jugador a la zona de eliminados
        if (teleportLost != null)
        {
            teleportLost.SendPlayerToLost(player);
        }

        // Comprobamos si seguía vivo para sumar puntos y actualizar supervivientes
        if (!aliveClients.Remove(clientId))
        {
            return;
        }

        int survivorsLeft = aliveClients.Count;
        int place = survivorsLeft + 1;
        int pts = survivorsLeft == 0 ? 8 : GetPointsForPosition(place);

        player.AddPoints(pts);
        PlayerEliminatedClientRpc(clientId, place, pts);

        if (survivorsLeft == 1)
        {
            GiveFirstPlace(aliveClients[0]);
            StartCoroutine(NextRoundRoutine());
        }
        else if (survivorsLeft == 0)
        {
            StartCoroutine(NextRoundRoutine());
        }
    }

    private void GiveFirstPlace(ulong winnerId)
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(winnerId, out var client) &&
            client.PlayerObject != null)
        {
            PlayerController winner = client.PlayerObject.GetComponentInParent<PlayerController>();
            if (winner != null)
            {
                winner.AddPoints(8);
            }
        }
    }

    private int GetPointsForPosition(int position)
    {
        if (position == 1) return 8;
        if (position == 2) return 6;
        if (position == 3) return 4;
        return 2;
    }

    private IEnumerator NextRoundRoutine()
    {
        roundFinished = true;
        yield return new WaitForSeconds(delayBeforeNextScene);

        if (nextMinigameLoader != null)
        {
            if (NextMinigameLoader.IsTieBreak())
                nextMinigameLoader.LoadRanking();
            else
                nextMinigameLoader.LoadRandomMinigame();
        }
    }

    [ClientRpc]
    private void PlayerEliminatedClientRpc(ulong clientId, int place, int pts)
    {
        // Avisamos en consola en las simulaciones de red
        Debug.Log($"Jugador {clientId} eliminado (puesto {place}, +{pts} pts)");
    }
}
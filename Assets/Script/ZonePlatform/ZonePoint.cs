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
        if (teleportLost == null)
        {
            teleportLost = FindFirstObjectByType<TeleportLost>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        roundFinished = false;
        aliveClients.Clear();

        if (!IsServer || NetworkManager.Singleton == null)
        {
            return;
        }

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

        StopAllCoroutines();
        aliveClients.Clear();
        roundFinished = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !IsSpawned || roundFinished)
        {
            return;
        }

        // Buscamos el PlayerController tanto en el collider como en sus padres
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.CompareTag("Player"))
        {
            return;
        }

        ulong clientId = player.OwnerClientId;

        // --- CAMBIO CLAVE: Teletransportamos SIEMPRE que toque la zona,
        // sin depender de si el jugador estaba en aliveClients ---
        if (teleportLost != null)
        {
            teleportLost.SendPlayerToLost(player);
        }

        // Ahora verificamos si el jugador sigue en la lista de vivos
        if (!aliveClients.Remove(clientId))
        {
            return;
        }

        // Calculamos cuántos jugadores quedan
        int survivorsLeft = aliveClients.Count;

        // Calculamos la posición y los puntos del jugador
        int place = survivorsLeft + 1;
        int pts = survivorsLeft == 0 ? 8 : GetPointsForPosition(place);

        // Añadimos los puntos al jugador
        player.AddPoints(pts);

        // Comprobamos si queda un solo jugador o ninguno
        if (survivorsLeft == 1)
        {
            // Damos los puntos al último jugador que queda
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
        // Comprobamos si existe el NetworkManager
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        // Buscamos al jugador que ha ganado
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(winnerId, out var client) &&
            client.PlayerObject != null)
        {
            PlayerController winner = client.PlayerObject.GetComponentInParent<PlayerController>();
            if (winner != null)
            {
                // Añadimos los puntos del primer puesto
                winner.AddPoints(8);
            }
        }
    }

    private int GetPointsForPosition(int position)
    {
        // Indicamos los puntos según la posición
        if (position == 1)
        {
            return 8;
        }

        if (position == 2)
        {
            return 6;
        }

        if (position == 3)
        {
            return 4;
        }

        return 2;
    }

    private IEnumerator NextRoundRoutine()
    {
        // Indicamos que la ronda ha terminado
        roundFinished = true;

        // Esperamos antes de cargar el siguiente minijuego
        yield return new WaitForSeconds(delayBeforeNextScene);

        // Si hay desempate nos venimos aqui
        if (nextMinigameLoader != null)
        {
            if (NextMinigameLoader.IsTieBreak())
                nextMinigameLoader.LoadRanking();
            else
                nextMinigameLoader.LoadRandomMinigame();
        }
    }
}
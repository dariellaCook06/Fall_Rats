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
        // Buscamos el objeto que teletransporta a los jugadores eliminados
        if (teleportLost == null)
        {
            teleportLost = FindFirstObjectByType<TeleportLost>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos los datos de la ronda
        roundFinished = false;
        aliveClients.Clear();

        // Comprobamos si somos el servidor
        if (!IsServer || NetworkManager.Singleton == null)
        {
            return;
        }

        // Guardamos los jugadores que siguen en la partida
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

        // Detenemos las corrutinas y limpiamos los datos
        StopAllCoroutines();
        aliveClients.Clear();

        // Cerramos la ronda
        roundFinished = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si podemos registrar al jugador
        if (!IsServer || !IsSpawned || roundFinished || !other.CompareTag("Player"))
        {
            return;
        }

        // Buscamos el controlador del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Comprobamos si el jugador sigue en la partida
        ulong clientId = player.OwnerClientId;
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

        // Enviamos al jugador a la zona de eliminados
        if (teleportLost != null)
        {
            teleportLost.SendPlayerToLost(player);
        }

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
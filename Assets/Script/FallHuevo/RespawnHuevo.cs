using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class RespawnHuevo : NetworkBehaviour
{
    [Header("Tag de los puntos de aparición")]
    public string respawnTag = "RespawnHuevo";

    private List<Transform> spawnPoints = new List<Transform>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos los puntos y colocamos a los jugadores
        FindSpawnPoints();
        AssignTeamsAndTeleportPlayers();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos la lista de puntos
        spawnPoints.Clear();
    }

    private void FindSpawnPoints()
    {
        // Limpiamos los puntos anteriores
        spawnPoints.Clear();

        // Buscamos los objetos con el tag indicado
        GameObject[] foundObjects = GameObject.FindGameObjectsWithTag(respawnTag);
        for (int i = 0; i < foundObjects.Length; i++)
        {
            if (foundObjects[i] != null)
            {
                // Guardamos los puntos encontrados
                spawnPoints.Add(foundObjects[i].transform);
            }
        }
    }

    private void AssignTeamsAndTeleportPlayers()
    {
        // Comprobamos si podemos repartir los equipos
        if (!IsServer || NetworkManager.Singleton == null || spawnPoints.Count == 0)
        {
            return;
        }

        // Creamos una lista para guardar los jugadores
        List<PlayerController> players = new List<PlayerController>();

        // Recorremos los jugadores conectados
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.CompareTag("Player"))
            {
                PlayerController player = client.PlayerObject.GetComponentInParent<PlayerController>();
                if (player != null)
                {
                    // Guardamos el jugador en la lista
                    players.Add(player);
                }
            }
        }

        // Guardamos el número de jugadores
        int totalPlayers = players.Count;
        if (totalPlayers == 0)
        {
            return;
        }

        // Mezclamos los jugadores para repartir los equipos aleatoriamente
        for (int i = players.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            PlayerController temp = players[i];
            players[i] = players[j];
            players[j] = temp;
        }

        // Calculamos los jugadores que tendrá el equipo 1
        int team1Count = (totalPlayers + 1) / 2;

        // Buscamos las cestas de cada equipo
        RoundTimer roundTimer = FindFirstObjectByType<RoundTimer>();
        CountEgg basket1 = roundTimer != null ? roundTimer.basketTeam1 : null;
        CountEgg basket2 = roundTimer != null ? roundTimer.basketTeam2 : null;

        // Creamos las listas de puntos para cada equipo
        List<Transform> team1Spawns = new List<Transform>();
        List<Transform> team2Spawns = new List<Transform>();

        if (basket1 != null && basket2 != null)
        {
            // Comprobamos qué cesta está más cerca de cada punto
            foreach (Transform spawn in spawnPoints)
            {
                float dist1 = Vector3.Distance(spawn.position, basket1.transform.position);
                float dist2 = Vector3.Distance(spawn.position, basket2.transform.position);

                if (dist1 <= dist2)
                {
                    team1Spawns.Add(spawn);
                }
                else
                {
                    team2Spawns.Add(spawn);
                }
            }
        }

        // Repartimos los puntos por mitad si falta alguno de los equipos
        if (team1Spawns.Count == 0 || team2Spawns.Count == 0)
        {
            team1Spawns.Clear();
            team2Spawns.Clear();

            int half = spawnPoints.Count / 2;
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                if (i < half)
                {
                    team1Spawns.Add(spawnPoints[i]);
                }
                else
                {
                    team2Spawns.Add(spawnPoints[i]);
                }
            }
        }

        // Guardamos el índice de cada equipo
        int team1Index = 0;
        int team2Index = 0;

        // Recorremos los jugadores para asignarles un equipo
        for (int i = 0; i < players.Count; i++)
        {
            PlayerController player = players[i];
            int teamNumber = (i < team1Count) ? 1 : 2;

            // Guardamos el equipo del jugador
            player.teamId.Value = teamNumber;

            // Buscamos el punto de aparición del equipo
            Transform targetPoint = GetSpawnPointForTeam(teamNumber, team1Spawns, team2Spawns, ref team1Index, ref team2Index);

            if (targetPoint != null)
            {
                // Teletransportamos al jugador al punto asignado
                TeleportPlayer(player, targetPoint.position);
                Debug.Log($"Jugador {player.OwnerClientId} -> Equipo {teamNumber} en {targetPoint.name}");
            }
        }

        // Repartimos los imanes de forma pareja entre ambos equipos en la escena del minijuego
        PlayerMagnet.AssignBalancedMagnets(players);
    }

    private Transform GetSpawnPointForTeam(
        int teamNumber,
        List<Transform> team1Spawns,
        List<Transform> team2Spawns,
        ref int team1Index,
        ref int team2Index)
    {
        // Comprobamos si el jugador pertenece al equipo 1
        if (teamNumber == 1)
        {
            if (team1Spawns.Count == 0)
            {
                return null;
            }

            // Guardamos el siguiente punto del equipo 1
            Transform point = team1Spawns[team1Index % team1Spawns.Count];
            team1Index++;
            return point;
        }
        else
        {
            if (team2Spawns.Count == 0)
            {
                return null;
            }

            // Guardamos el siguiente punto del equipo 2
            Transform point = team2Spawns[team2Index % team2Spawns.Count];
            team2Index++;
            return point;
        }
    }

    private void TeleportPlayer(PlayerController player, Vector3 targetPos)
    {
        // Comprobamos si somos el servidor y existe el jugador
        if (!IsServer || player == null)
        {
            return;
        }

        // Buscamos el Rigidbody del jugador
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                // Reiniciamos la velocidad del jugador
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Cambiamos la posición del Rigidbody
            rb.position = targetPos;
        }

        // Colocamos al jugador en la nueva posición
        player.transform.position = targetPos;
    }
}
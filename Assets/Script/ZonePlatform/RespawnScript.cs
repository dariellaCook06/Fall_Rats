using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class RespawnScript : NetworkBehaviour
{
    public bool canDrop = false;

    private readonly List<ulong> assignedClientIds = new List<ulong>();
    private readonly List<Vector3> assignedPositions = new List<Vector3>();
    private readonly List<Transform> freeSpawns = new List<Transform>();
    private bool countdownStarted = false;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos los datos de los jugadores
        canDrop = false;
        countdownStarted = false;
        assignedClientIds.Clear();
        assignedPositions.Clear();
        freeSpawns.Clear();

        // Buscamos los puntos de aparición
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Respawn"))
        {
            freeSpawns.Add(go.transform);
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas y limpiamos los datos
        StopAllCoroutines();
        canDrop = false;
        countdownStarted = false;
        assignedClientIds.Clear();
        assignedPositions.Clear();
        freeSpawns.Clear();
    }

    private void Update()
    {
        // Comprobamos si podemos asignar los puntos de aparición
        if (!IsServer || canDrop || NetworkManager.Singleton == null)
        {
            return;
        }

        // Recorremos los jugadores de la partida
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            // Buscamos el NetworkObject del jugador
            NetworkObject playerNetObj = client.PlayerObject;
            if (playerNetObj == null || !playerNetObj.CompareTag("Player"))
            {
                continue;
            }

            // Buscamos si el jugador ya tiene un punto asignado
            int index = assignedClientIds.IndexOf(client.ClientId);
            if (index < 0 && freeSpawns.Count > 0)
            {
                // Elegimos un punto de aparición aleatorio
                int randomIndex = Random.Range(0, freeSpawns.Count);
                Vector3 chosenPos = freeSpawns[randomIndex].position;
                freeSpawns.RemoveAt(randomIndex);

                // Guardamos el jugador y su posición
                assignedClientIds.Add(client.ClientId);
                assignedPositions.Add(chosenPos);
                index = assignedClientIds.Count - 1;
            }

            // Mantenemos al jugador en su posición asignada
            if (index >= 0)
            {
                HoldPlayerClientRpc(playerNetObj.NetworkObjectId, assignedPositions[index]);
            }
        }

        // Comprobamos si todos los jugadores tienen un punto asignado
        int connectedCount = NetworkManager.Singleton.ConnectedClientsList.Count;
        if (!countdownStarted && connectedCount > 0 && assignedClientIds.Count >= connectedCount)
        {
            countdownStarted = true;
            StartCoroutine(ReleaseAfterDelay());
        }
    }

    private IEnumerator ReleaseAfterDelay()
    {
        // Esperamos antes de dejar caer a los jugadores
        yield return new WaitForSeconds(3f);

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            yield break;
        }

        // Permitimos que los jugadores puedan caer
        canDrop = true;
        ReleaseClientRpc();
    }

    [ClientRpc]
    private void HoldPlayerClientRpc(ulong netId, Vector3 pos)
    {
        // Comprobamos si existe el NetworkManager
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.SpawnManager == null)
        {
            return;
        }

        // Buscamos al jugador por su NetworkObjectId
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(netId, out NetworkObject netObj) && netObj != null)
        {
            // Colocamos al jugador en su punto de aparición
            netObj.transform.position = pos;

            // Buscamos el Rigidbody del jugador
            Rigidbody rb = netObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Bloqueamos el movimiento del jugador
                rb.isKinematic = true;
            }
        }
    }

    [ClientRpc]
    private void ReleaseClientRpc()
    {
        // Permitimos que los jugadores puedan caer
        canDrop = true;

        // Recorremos los jugadores de la partida
        foreach (GameObject p in GameObject.FindGameObjectsWithTag("Player"))
        {
            // Buscamos el Rigidbody del jugador
            Rigidbody rb = p.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Activamos el movimiento del jugador
                rb.isKinematic = false;
            }
        }
    }
}
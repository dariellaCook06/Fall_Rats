using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LobbySpawnPoint : NetworkBehaviour
{
    public string spawnTag = "RespawnPlayerLobby";
    public Transform respawnPlayerLobby;
    public float spawnRadius = 0f;

    // Puntos que todavía no han salido en esta ronda
    private readonly List<Transform> remainingPoints = new List<Transform>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (!IsServer || NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Por si al cargar ya había jugadores conectados (por ejemplo, al volver del ranking)
        StartCoroutine(PlaceAllWhenReady());
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
        SceneManager.sceneLoaded -= OnSceneLoaded;

        StopAllCoroutines();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsServer && scene.name == "Lobby")
        {
            StartCoroutine(PlaceAllWhenReady());
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;
        StartCoroutine(PlacePlayerWhenReady(clientId));
    }

    private IEnumerator PlaceAllWhenReady()
    {
        // Esperamos a que existan los puntos con el tag en la escena
        int guard = 0;
        while (guard++ < 120)
        {
            RefillPoints();
            if (remainingPoints.Count > 0) break;
            yield return null;
        }

        // Dejamos un FixedUpdate para que la física y colliders estén listos
        yield return new WaitForFixedUpdate();

        if (NetworkManager.Singleton == null) yield break;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null)
            {
                MoveToSpawn(client.PlayerObject);
            }
        }
    }

    private IEnumerator PlacePlayerWhenReady(ulong clientId)
    {
        // Esperamos a que nazca el PlayerObject del cliente recién conectado
        for (int i = 0; i < 60; i++)
        {
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null)
            {
                yield return new WaitForFixedUpdate();
                MoveToSpawn(client.PlayerObject);
                yield break;
            }
            yield return null;
        }
    }

    private void RefillPoints()
    {
        remainingPoints.Clear();

        if (!string.IsNullOrEmpty(spawnTag))
        {
            GameObject[] found = GameObject.FindGameObjectsWithTag(spawnTag);
            foreach (GameObject obj in found)
            {
                if (obj != null)
                {
                    remainingPoints.Add(obj.transform);
                }
            }
        }
    }

    private Transform GetRandomPointNoRepeat()
    {
        if (remainingPoints.Count == 0)
        {
            RefillPoints();
        }

        if (remainingPoints.Count == 0)
        {
            return respawnPlayerLobby;
        }

        int index = Random.Range(0, remainingPoints.Count);
        Transform chosen = remainingPoints[index];
        remainingPoints.RemoveAt(index);

        return chosen;
    }

    private void MoveToSpawn(NetworkObject playerNetObj)
    {
        Transform chosen = GetRandomPointNoRepeat();
        if (playerNetObj == null || chosen == null) return;

        Vector3 pos = chosen.position;
        if (spawnRadius > 0f)
        {
            Vector2 r = Random.insideUnitCircle * spawnRadius;
            pos += new Vector3(r.x, 0f, r.y);
        }

        Rigidbody rb = playerNetObj.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos;
            rb.rotation = chosen.rotation;
        }

        playerNetObj.transform.SetPositionAndRotation(pos, chosen.rotation);
    }
}
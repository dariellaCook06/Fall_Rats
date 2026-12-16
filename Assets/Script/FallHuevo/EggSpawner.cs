using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class EggSpawner : NetworkBehaviour
{
    [Header("Prefab y cantidad")]
    public NetworkObject eggPrefab;
    public int eggCount = 25;
    public float initialSpawnDelay = 0f;
    public float spawnInterval = 1f;
    public float minSpawnInterval = 0.5f;
    public float maxSpawnInterval = 1.5f;
    public bool useRandomInterval = false;

    [Header("Área de aparición (centro y tamaño)")]
    public Vector3 spawnCenter = Vector3.zero;
    public Vector3 spawnAreaSize = new Vector3(14f, 0f, 10f);

    public AudioClip eggSpawnClip;

    private readonly List<NetworkObject> spawnedEggs = new List<NetworkObject>();

    public void StopSpawning()
    {
        // Detenemos la aparición de huevos
        StopAllCoroutines();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Iniciamos la aparición de huevos
        StartCoroutine(SpawnEggsRoutine());
    }

    public override void OnNetworkDespawn()
    {
        // Detenemos las corrutinas
        StopAllCoroutines();

        base.OnNetworkDespawn();

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Recorremos los huevos que han aparecido
        foreach (NetworkObject egg in spawnedEggs)
        {
            // Comprobamos si el huevo existe y está en la partida
            if (egg != null && egg.IsSpawned)
            {
                egg.Despawn(true);
            }
        }

        // Limpiamos la lista de huevos
        spawnedEggs.Clear();
    }

    private IEnumerator SpawnEggsRoutine()
    {
        // Comprobamos si tenemos el prefab del huevo
        if (eggPrefab == null)
        {
            yield break;
        }

        if (initialSpawnDelay > 0f)
        {
            yield return new WaitForSeconds(initialSpawnDelay);
        }

        // Repetimos la aparición según la cantidad indicada
        for (int i = 0; i < eggCount; i++)
        {
            float waitTime = useRandomInterval ? Random.Range(minSpawnInterval, maxSpawnInterval) : spawnInterval;

            // Esperamos el tiempo indicado entre cada aparición
            yield return new WaitForSeconds(waitTime);

            // Comprobamos si podemos seguir creando huevos
            if (!IsServer || eggPrefab == null)
            {
                yield break;
            }

            // Calculamos una posición aleatoria dentro del área
            Vector3 randomOffset = new Vector3(
                Random.Range(-spawnAreaSize.x * 0.5f, spawnAreaSize.x * 0.5f),
                Random.Range(-spawnAreaSize.y * 0.5f, spawnAreaSize.y * 0.5f),
                Random.Range(-spawnAreaSize.z * 0.5f, spawnAreaSize.z * 0.5f)
            );

            // Calculamos la posición donde aparecerá el huevo
            Vector3 spawnPos = transform.position + spawnCenter + randomOffset;

            // Creamos el huevo y lo añadimos a la partida
            NetworkObject eggInstance = Instantiate(eggPrefab, spawnPos, Quaternion.identity);
            eggInstance.Spawn(true);

            PlayEggSpawnSoundClientRpc();

            // Guardamos el huevo en la lista
            spawnedEggs.Add(eggInstance);
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayEggSpawnSoundClientRpc()
    {
        if (eggSpawnClip != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(eggSpawnClip);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Dibujamos el área donde aparecerán los huevos
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + spawnCenter, spawnAreaSize);
    }
}
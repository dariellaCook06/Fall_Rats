using Unity.Netcode;
using UnityEngine;

public class BouncePlatform : NetworkBehaviour
{
    public float bounceForce = 12f;

    private Rigidbody rb;

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Configuramos el Rigidbody para mantener la plataforma fija
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos el controlador del jugador que ha tocado la plataforma
        PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Buscamos el NetworkObject del jugador
        NetworkObject playerNetObj = player.GetComponent<NetworkObject>();
        if (playerNetObj == null || !playerNetObj.IsSpawned)
        {
            return;
        }

        // Aplicamos el rebote al jugador
        ApplyBounce(playerNetObj);
    }

    private void ApplyBounce(NetworkObject obj)
    {
        // Comprobamos si somos el servidor y tenemos el objeto del jugador
        if (!IsServer || obj == null)
        {
            return;
        }

        // Buscamos el objeto del jugador dentro de los objetos de la red
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SpawnManager != null)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(obj.NetworkObjectId, out NetworkObject spawnedObj) && spawnedObj != null)
            {
                // Buscamos el Rigidbody del jugador
                Rigidbody targetRb = spawnedObj.GetComponent<Rigidbody>();
                if (targetRb != null && !targetRb.isKinematic)
                {
                    // Aplicamos una fuerza hacia arriba
                    targetRb.AddForce(Vector3.up * bounceForce, ForceMode.Impulse);
                    BounceClientRpc(spawnedObj.OwnerClientId);
                }
            }
        }
    }

    [ClientRpc]
    private void BounceClientRpc(ulong clientId)
    {
        // Mostramos el jugador que ha recibido el rebote
        Debug.Log($"[RED] Rebote del jugador {clientId}");
    }
}
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class KillCube : NetworkBehaviour
{
    public ZoneCarrera zoneCarrera;
    public Transform fallbackSpawn;

    private Rigidbody rb;

    private void Awake()
    {
        // Buscamos el Rigidbody del objeto
        rb = GetComponent<Rigidbody>();

        // Buscamos la zona de carrera si no está asignada
        if (zoneCarrera == null)
        {
            zoneCarrera = FindFirstObjectByType<ZoneCarrera>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Buscamos la zona de carrera si todavía no está asignada
        if (zoneCarrera == null)
        {
            zoneCarrera = FindFirstObjectByType<ZoneCarrera>();
        }

        // Configuramos el Rigidbody para mantener el objeto fijo sin física local extra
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
        // Solo el servidor procesa la lógica de colisión y respawn
        if (!IsServer)
        {
            return;
        }

        // Buscamos el controlador del jugador que ha tocado el objeto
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

        // Guardamos el ID del jugador y la posición destino
        ulong clientId = playerNetObj.OwnerClientId;
        Vector3 targetPos = fallbackSpawn != null ? fallbackSpawn.position : player.transform.position;

        // Teletransportamos al jugador a su checkpoint o posición alternativa en el servidor
        if (zoneCarrera != null)
        {
            zoneCarrera.TeleportToCheckpoint(player, targetPos);
        }
        else
        {
            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            if (playerRb != null)
            {
                if (!playerRb.isKinematic)
                {
                    playerRb.linearVelocity = Vector3.zero;
                    playerRb.angularVelocity = Vector3.zero;
                }

                playerRb.position = targetPos;
            }

            NetworkTransform networkTransform = player.GetComponent<NetworkTransform>();
            if (networkTransform != null)
            {
                networkTransform.Teleport(targetPos, player.transform.rotation, player.transform.localScale);
            }
            else
            {
                player.transform.position = targetPos;
            }

            player.ResetExternalVelocity();
        }

        // Avisamos a los clientes de que el jugador ha vuelto al checkpoint
        DiedClientRpc(clientId);
    }

    [ClientRpc]
    private void DiedClientRpc(ulong clientId)
    {
        // Mostramos el jugador que ha vuelto a su checkpoint
        Debug.Log($"Jugador {clientId} tocó KillCube y volvió a su checkpoint");
    }
}
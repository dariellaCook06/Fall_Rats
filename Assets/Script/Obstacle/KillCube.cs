using Unity.Netcode;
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

        // Configuramos el Rigidbody para mantener el objeto fijo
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

        // Guardamos el ID del jugador y su posición
        ulong clientId = playerNetObj.OwnerClientId;
        Vector3 targetPos = player.transform.position;

        // Guardamos la posición de aparición alternativa si está asignada
        if (fallbackSpawn != null)
        {
            targetPos = fallbackSpawn.position;
        }

        // Teletransportamos al jugador a su checkpoint si tenemos la zona de carrera
        if (zoneCarrera != null)
        {
            zoneCarrera.TeleportToCheckpoint(player, targetPos);
        }
        else
        {
            // Buscamos el Rigidbody del jugador
            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            if (playerRb != null)
            {
                // Detenemos el movimiento del jugador
                if (!playerRb.isKinematic)
                {
                    playerRb.linearVelocity = Vector3.zero;
                    playerRb.angularVelocity = Vector3.zero;
                }

                // Colocamos al jugador en la posición indicada
                playerRb.position = targetPos;
            }

            // Actualizamos la posición del jugador
            player.transform.position = targetPos;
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
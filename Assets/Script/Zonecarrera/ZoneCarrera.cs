using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ZoneCarrera : NetworkBehaviour
{
    private List<ulong> clientIds = new List<ulong>();
    private List<Vector3> checkpointPositions = new List<Vector3>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Limpiamos los datos de los checkpoints
        clientIds.Clear();
        checkpointPositions.Clear();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos los datos de los checkpoints
        clientIds.Clear();
        checkpointPositions.Clear();
    }

    public void SaveCheckpoint(ulong clientId, Vector3 checkpointPos)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos si el jugador ya tiene un checkpoint guardado
        int index = clientIds.IndexOf(clientId);
        if (index >= 0)
        {
            // Actualizamos la posición del checkpoint
            checkpointPositions[index] = checkpointPos;
        }
        else
        {
            // Guardamos el jugador y su checkpoint
            clientIds.Add(clientId);
            checkpointPositions.Add(checkpointPos);
        }
    }

    public bool TryGetCheckpoint(ulong clientId, out Vector3 checkpointPos)
    {
        // Buscamos el checkpoint del jugador
        int index = clientIds.IndexOf(clientId);
        if (index >= 0)
        {
            // Devolvemos la posición guardada
            checkpointPos = checkpointPositions[index];
            return true;
        }

        // Indicamos que no hay ningún checkpoint guardado
        checkpointPos = Vector3.zero;
        return false;
    }

    public void TeleportToCheckpoint(PlayerController player, Vector3 fallbackPos)
    {
        // Comprobamos si podemos teletransportar al jugador
        if (!IsServer || player == null)
        {
            return;
        }

        // Guardamos la posición inicial por si no hay checkpoint
        Vector3 targetPos = fallbackPos;
        if (TryGetCheckpoint(player.OwnerClientId, out Vector3 savedPos))
        {
            targetPos = savedPos;
        }

        // Buscamos el Rigidbody del jugador
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Detenemos el movimiento del jugador
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Actualizamos la posición del Rigidbody
            rb.position = targetPos;
        }

        // Colocamos al jugador en la posición del checkpoint
        player.transform.position = targetPos;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Comprobamos si ha entrado un jugador
        if (!other.CompareTag("Player"))
        {
            return;
        }

        // Buscamos el controlador del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Comprobamos si el jugador tiene un checkpoint guardado
        if (TryGetCheckpoint(player.OwnerClientId, out Vector3 targetPos))
        {
            // Teletransportamos al jugador al checkpoint
            TeleportToCheckpoint(player, targetPos);
        }
    }
}

using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class ZoneCarrera : NetworkBehaviour
{
    public Transform defaultSpawn;

    private List<ulong> clientIds = new List<ulong>();
    private List<Vector3> checkpointPositions = new List<Vector3>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Limpiamos los datos de los checkpoints al iniciar en red
        clientIds.Clear();
        checkpointPositions.Clear();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos los datos de los checkpoints al salir de red
        clientIds.Clear();
        checkpointPositions.Clear();
    }

    public void SaveCheckpoint(ulong clientId, Vector3 checkpointPos)
    {
        // Solo el servidor guarda o actualiza checkpoints
        if (!IsServer)
        {
            return;
        }

        int index = clientIds.IndexOf(clientId);
        if (index >= 0)
        {
            // Actualizamos la posición del checkpoint existente
            checkpointPositions[index] = checkpointPos;
        }
        else
        {
            // Registramos al jugador y su nuevo checkpoint
            clientIds.Add(clientId);
            checkpointPositions.Add(checkpointPos);
        }
    }

    public bool TryGetCheckpoint(ulong clientId, out Vector3 checkpointPos)
    {
        int index = clientIds.IndexOf(clientId);
        if (index >= 0)
        {
            checkpointPos = checkpointPositions[index];
            return true;
        }

        checkpointPos = Vector3.zero;
        return false;
    }

    public void TeleportToCheckpoint(PlayerController player, Vector3 fallbackPos)
    {
        // Solo el servidor ejecuta el teletransporte autoritativo
        if (!IsServer || player == null)
        {
            return;
        }

        // Usamos el checkpoint guardado si existe; si no, usamos fallbackPos
        Vector3 targetPos = fallbackPos;
        if (TryGetCheckpoint(player.OwnerClientId, out Vector3 savedPos))
        {
            targetPos = savedPos;
        }

        // Detenemos el Rigidbody en el servidor antes de reubicar
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.position = targetPos;
        }

        NetworkTransform networkTransform = player.GetComponent<NetworkTransform>();
        if (networkTransform != null)
        {
            networkTransform.Teleport(targetPos, player.transform.rotation, player.transform.localScale);
        }
        else
        {
            // Actualizamos el Transform en el servidor para que NetworkTransform lo sincronice
            player.transform.position = targetPos;
        }

        player.ResetExternalVelocity();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Solo el servidor valida entradas al trigger
        if (!IsServer)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Si tiene checkpoint vamos a él; si no, usamos defaultSpawn si está asignado
        if (TryGetCheckpoint(player.OwnerClientId, out Vector3 targetPos))
        {
            TeleportToCheckpoint(player, targetPos);
        }
        else if (defaultSpawn != null)
        {
            TeleportToCheckpoint(player, defaultSpawn.position);
        }
    }
}
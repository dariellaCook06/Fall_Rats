using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class TeleportLost : NetworkBehaviour
{
    public Transform lostPoint;

    public void SendPlayerToLost(PlayerController player)
    {
        // Solo el servidor ejecuta la reubicación autoritativa
        if (!IsServer || player == null || lostPoint == null)
        {
            return;
        }

        Vector3 targetPos = lostPoint.position;

        // Reseteamos velocidades si el Rigidbody no es cinemático y fijamos la posición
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
            // Actualizamos el Transform en el servidor para que NetworkTransform lo replique
            player.transform.position = targetPos;
        }

        player.ResetExternalVelocity();
    }
}
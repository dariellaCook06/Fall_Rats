using Unity.Netcode;
using UnityEngine;

public class TeleportLost : NetworkBehaviour
{
    public Transform lostPoint;

    public void SendPlayerToLost(PlayerController player)
    {
        // Comprobamos si podemos teletransportar al jugador
        if (!IsServer || player == null || lostPoint == null)
        {
            return;
        }

        // Guardamos la posición de la zona de eliminados
        Vector3 targetPos = lostPoint.position;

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

        // Colocamos al jugador en la zona de eliminados
        player.transform.position = targetPos;
    }
}
using Unity.Netcode;
using UnityEngine;

public class TeleportLost : NetworkBehaviour
{
    public Transform lostPoint;

    public void SendPlayerToLost(PlayerController player)
    {
        // Solo el servidor puede teletransportar de forma autoritativa
        if (!IsServer || player == null || lostPoint == null)
        {
            return;
        }

        Vector3 targetPos = lostPoint.position;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.MovePosition(targetPos);
        }

        player.transform.position = targetPos;
    }
}

using Unity.Netcode;
using UnityEngine;

public class CheckpointZone : NetworkBehaviour
{
    public ZoneCarrera zoneCarrera;

    private void Awake()
    {
        // Comprobamos que el collider de la zona sea un trigger
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            box.isTrigger = true;
        }

        // Buscamos la zona de carrera si no está asignada
        if (zoneCarrera == null)
        {
            zoneCarrera = FindFirstObjectByType<ZoneCarrera>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Buscamos la zona de carrera si no está asignada
        if (zoneCarrera == null)
        {
            zoneCarrera = FindFirstObjectByType<ZoneCarrera>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos que estemos en el servidor y que exista la zona
        if (!IsServer || zoneCarrera == null)
        {
            return;
        }

        // Buscamos el PlayerController del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Guardamos la posición del checkpoint del jugador
        zoneCarrera.SaveCheckpoint(player.OwnerClientId, transform.position);
    }
}

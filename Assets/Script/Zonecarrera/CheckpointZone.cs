using Unity.Netcode;
using UnityEngine;

public class CheckpointZone : NetworkBehaviour
{
    public ZoneCarrera zoneCarrera;

    private void Awake()
    {
        // Buscamos el BoxCollider de la zona
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            // Indicamos que el collider sea un trigger
            box.isTrigger = true;
        }

        // Buscamos la zona de carrera si no está asignada
        if (zoneCarrera == null)
        {
            zoneCarrera = FindFirstObjectByType<ZoneCarrera>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si podemos guardar el checkpoint
        if (!IsServer || !other.CompareTag("Player") || zoneCarrera == null)
        {
            return;
        }

        // Buscamos el controlador del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        // Guardamos la posición del checkpoint del jugador
        zoneCarrera.SaveCheckpoint(player.OwnerClientId, transform.position);
    }
}

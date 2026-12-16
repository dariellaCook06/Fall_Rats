using Unity.Netcode;
using UnityEngine;

public class CheckpointZone : NetworkBehaviour
{
    public ZoneCarrera zoneCarrera;

    public AudioClip sonidoRespawn;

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

        // Reproducimos el sonido solo en el cliente del jugador que tocó el checkpoint
        PlayRespawnSoundClientRpc(player.OwnerClientId);
    }

    [ClientRpc]
    private void PlayRespawnSoundClientRpc(ulong targetClientId)
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.LocalClientId != targetClientId)
        {
            return;
        }

        if (sonidoRespawn != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoRespawn);
            }
        }
    }
}
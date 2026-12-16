using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SuperSpeedPlayyer : NetworkBehaviour
{
    public float maxSpawnDelay = 10f;

    public float extraSpeed = 6f;

    public float buffDuration = 20f;

    public Collider triggerCube;

    public GameObject visualObject;

    public AudioClip superSpeedClip;

    private bool hasSpawnedOnce = false;
    private bool alreadyCollected = false;
    private bool isActive = false;

    private void Awake()
    {
        // Añadimos el script al collider para detectar al jugador
        if (triggerCube != null && triggerCube.GetComponent<SpeedTriggerChild>() == null)
        {
            SpeedTriggerChild childRelay = triggerCube.gameObject.AddComponent<SpeedTriggerChild>();
            childRelay.parentPickup = this;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Ocultamos el power-up al iniciar
        SetPickupState(false);

        // Comprobamos que estemos en el servidor
        if (IsServer)
        {
            // Iniciamos la aparición del power-up
            StartCoroutine(SpawnOnceRoutine());
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas al salir de la red
        StopAllCoroutines();
    }

    private IEnumerator SpawnOnceRoutine()
    {
        // Comprobamos que el power-up no haya aparecido ni se haya recogido
        if (hasSpawnedOnce || alreadyCollected) yield break;

        // Esperamos un tiempo aleatorio antes de aparecer
        float waitTime = Random.Range(0f, Mathf.Clamp(maxSpawnDelay, 0f, 10f));
        yield return new WaitForSeconds(waitTime);

        // Comprobamos que el power-up siga disponible
        if (hasSpawnedOnce || alreadyCollected) yield break;

        // Indicamos que el power-up ha aparecido y está activo
        hasSpawnedOnce = true;
        isActive = true;

        // Mostramos el power-up en servidor y clientes
        SetPickupStateClientRpc(true);
    }

    public void HandleChildTriggerEnter(Collider other)
    {
        // Comprobamos que estemos en el servidor
        if (!IsServer) return;

        // Comprobamos que el power-up esté disponible
        if (!isActive || alreadyCollected) return;

        // Buscamos el PlayerController del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // Indicamos que el power-up ya se ha recogido
        alreadyCollected = true;
        isActive = false;

        // Ocultamos el power-up en servidor y clientes
        SetPickupStateClientRpc(false);

        // Reproducimos el sonido de supervelocidad en servidor y clientes
        PlaySuperSpeedSoundClientRpc();

        // Activamos la supervelocidad en el jugador
        player.ActivateSuperSpeed(extraSpeed, buffDuration);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlaySuperSpeedSoundClientRpc()
    {
        // Reproducimos el clip si está asignado y hay AudioSource
        if (superSpeedClip != null)
        {
            AudioSource audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(superSpeedClip);
            }
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SetPickupStateClientRpc(bool active)
    {
        // Actualizamos el estado del power-up
        SetPickupState(active);
    }

    private void SetPickupState(bool active)
    {
        // Mostramos u ocultamos el objeto visual
        if (visualObject != null)
        {
            visualObject.SetActive(active);
        }

        // Activamos o desactivamos el collider
        if (triggerCube != null)
        {
            triggerCube.enabled = active;
        }
    }

    public class SpeedTriggerChild : MonoBehaviour
    {
        [HideInInspector] public SuperSpeedPlayyer parentPickup;

        private void OnTriggerEnter(Collider other)
        {
            // Comprobamos que exista el power-up
            if (parentPickup != null)
            {
                // Indicamos que un jugador ha entrado en el trigger
                parentPickup.HandleChildTriggerEnter(other);
            }
        }
    }
}
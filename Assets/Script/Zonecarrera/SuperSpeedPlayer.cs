using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SuperSpeedPlayyer : NetworkBehaviour
{
    // Tiempo máximo en segundos para aparecer entre 0 y 10
    public float maxSpawnDelay = 10f;

    // Velocidad extra que suma al movimiento del jugador
    public float extraSpeed = 6f;

    // Duración de la supervelocidad al recogerlo dura 20 s
    public float buffDuration = 20f;

    // Cubo hijo con BoxCollider en Is Trigger
    public Collider triggerCube;

    // Objeto visual del power-up
    public GameObject visualObject;

    private bool hasSpawnedOnce = false;
    private bool alreadyCollected = false;
    private bool isActive = false;

    private void Awake()
    {
        // Comprobamos si tiene un cubo trigger asignado
        if (triggerCube != null && triggerCube.GetComponent<SpeedTriggerChild>() == null)
        {
            // Añadimos el script para detectar al jugador
            SpeedTriggerChild childRelay = triggerCube.gameObject.AddComponent<SpeedTriggerChild>();
            childRelay.parentPickup = this;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Ocultamos el power-up al empezar
        SetPickupState(false);

        // Comprobamos si somos el servidor
        if (IsServer)
        {
            // Indicamos cuándo aparecerá el power-up
            StartCoroutine(SpawnOnceRoutine());
        }
    }

    private IEnumerator SpawnOnceRoutine()
    {
        // Comprobamos si ya ha aparecido o ha sido recogido
        if (hasSpawnedOnce || alreadyCollected) yield break;

        // Calculamos el tiempo aleatorio para aparecer
        float waitTime = Random.Range(0f, Mathf.Clamp(maxSpawnDelay, 0f, 10f));
        yield return new WaitForSeconds(waitTime);

        // Comprobamos si ya ha aparecido o ha sido recogido
        if (hasSpawnedOnce || alreadyCollected) yield break;

        // Indicamos que el power-up está activo
        hasSpawnedOnce = true;
        isActive = true;

        // Mostramos el power-up a todos los jugadores
        SetPickupStateClientRpc(true);
    }

    public void HandleChildTriggerEnter(Collider other)
    {
        // Comprobamos si somos el servidor
        if (!IsServer) return;

        // Comprobamos si el power-up está disponible
        if (!isActive || alreadyCollected) return;

        // Buscamos el controlador del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // Indicamos que ya ha sido recogido
        alreadyCollected = true;
        isActive = false;

        // Ocultamos el power-up a todos los jugadores
        SetPickupStateClientRpc(false);

        // Activamos la supervelocidad del jugador
        player.ActivateSuperSpeed(extraSpeed, buffDuration);

        // Indicamos a todos los jugadores que se ha activado
        SuperSpeedActivatedClientRpc(player.NetworkObjectId, extraSpeed, buffDuration);
    }

    [ClientRpc]
    private void SetPickupStateClientRpc(bool active)
    {
        // Actualizamos el estado del power-up
        SetPickupState(active);
    }

    [ClientRpc]
    private void SuperSpeedActivatedClientRpc(ulong playerNetworkId, float addedSpeed, float duration)
    {
        // Mostramos la información de la supervelocidad
        Debug.Log($"Supervelocidad (+{addedSpeed}) durante {duration}s en jugador {playerNetworkId}");
    }

    private void SetPickupState(bool active)
    {
        // Comprobamos si tiene un objeto visual
        if (visualObject != null)
        {
            // Mostramos u ocultamos el power-up
            visualObject.SetActive(active);
        }

        // Comprobamos si tiene un cubo trigger
        if (triggerCube != null)
        {
            // Activamos o desactivamos la recogida
            triggerCube.enabled = active;
        }
    }

    public class SpeedTriggerChild : MonoBehaviour
    {
        [HideInInspector] public SuperSpeedPlayyer parentPickup;

        private void OnTriggerEnter(Collider other)
        {
            // Comprobamos si tiene el power-up principal
            if (parentPickup != null)
            {
                // Indicamos que el jugador ha entrado en el trigger
                parentPickup.HandleChildTriggerEnter(other);
            }
        }
    }
}
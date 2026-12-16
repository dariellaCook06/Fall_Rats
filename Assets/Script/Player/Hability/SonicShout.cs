using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class SonicShout : NetworkBehaviour
{
    [Tooltip("Cuánto tiempo dura el grito y se ve el efecto")]
    public float duration = 3f;

    [Tooltip("Radio del empuje")]
    public float radius = 5f;

    [Tooltip("Fuerza aplicada a cada objeto")]
    public float pushForce = 20f;

    [Tooltip("Arrastra aquí el objeto visual (ShoutVisual)")]
    public GameObject shoutAreaVisual;

    public AudioClip sonidoGrito;

    private Animator animator;
    private float timer;

    private void Awake()
    {
        // Buscamos el Animator del personaje
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        // Solo el jugador local puede activarlo
        if (!IsOwner || Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ShoutServerRpc();
        }
    }

    [ServerRpc]
    private void ShoutServerRpc()
    {
        // Si ya está activo, no lo reiniciamos
        if (timer > 0f) return;

        timer = duration;
        SetVisualClientRpc(true);
        PlayRoarClientRpc();
    }

    [ClientRpc]
    private void SetVisualClientRpc(bool active)
    {
        if (shoutAreaVisual != null)
        {
            shoutAreaVisual.SetActive(active);
        }
    }

    [ClientRpc]
    private void PlayRoarClientRpc()
    {
        if (animator != null)
        {
            animator.SetTrigger("Roar");
        }

        // Solo el jugador dueño escucha el sonido en bucle del grito
        if (!IsOwner) return;

        if (sonidoGrito != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.clip = sonidoGrito;
                audio.loop = true;
                audio.Play();
            }
        }
    }

    [ClientRpc]
    private void StopRoarSoundClientRpc()
    {
        if (!IsOwner) return;

        AudioSource audio = GetComponent<AudioSource>();
        if (audio != null && audio.clip == sonidoGrito && audio.isPlaying)
        {
            audio.Stop();
            audio.loop = false;
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer || timer <= 0f) return;

        timer -= Time.fixedDeltaTime;

        if (timer <= 0f)
        {
            SetVisualClientRpc(false);
            StopRoarSoundClientRpc();
            return;
        }

        // Empujamos todo lo que tenga Rigidbody dentro del radio
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);

        Rigidbody ownRb = GetComponent<Rigidbody>();

        List<PlayerController> pushedPlayers = new List<PlayerController>();

        foreach (Collider hit in hits)
        {
            if (hit == null) continue;

            PlayerController player = hit.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                if (player.gameObject == gameObject) continue;
                if (pushedPlayers.Contains(player)) continue;

                pushedPlayers.Add(player);

                Vector3 pushDir = player.transform.position - transform.position;
                player.ApplyKnockback(pushDir, pushForce);
                continue;
            }

            Rigidbody targetRb = hit.attachedRigidbody;

            // No empujar al que grita
            if (targetRb == null || targetRb.isKinematic || targetRb == ownRb) continue;

            Vector3 dir = (targetRb.position - transform.position).normalized;
            targetRb.AddForce(dir * pushForce, ForceMode.Force);
        }
    }
}
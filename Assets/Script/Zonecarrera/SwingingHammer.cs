using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class SwingingHammer : NetworkBehaviour
{
    [Header("Giro horizontal")]
    public float spinSpeed = 180f;
    public bool invertDirection = false;

    [Header("Golpe")]
    public bool canHitPlayers = true;
    public float pushForce = 20f;
    public float upwardPush = 0.5f;
    public float hitCooldown = 0.2f;

    public AudioClip sonidoImpacto;

    private Rigidbody rb;
    private readonly Dictionary<ulong, float> lastHitTimes = new Dictionary<ulong, float>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Configuramos el Rigidbody como cinemático para moverlo desde el servidor
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (IsSpawned && !IsServer) return;

        // Indicamos la dirección del giro
        float dir = invertDirection ? -1f : 1f;

        // Calculamos el giro horizontal sobre el eje Y
        Quaternion step = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * step);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si el martillo puede golpear al jugador
        if (!canHitPlayers) return;
        if (IsSpawned && !IsServer) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.collider.GetComponentInParent<Rigidbody>();
        if (playerRb == null || playerRb.isKinematic) return;

        PlayerController player = playerRb.GetComponent<PlayerController>();
        if (player == null || !player.IsSpawned) return;

        ulong clientId = player.OwnerClientId;

        if (lastHitTimes.TryGetValue(clientId, out float lastHit) &&
            Time.time - lastHit < hitCooldown)
        {
            return;
        }

        lastHitTimes[clientId] = Time.time;

        // Calculamos la dirección del empujón
        Vector3 pushDir = player.transform.position - transform.position;
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude > 0.0001f)
        {
            pushDir.Normalize();
        }

        // Aplicamos el empujón al jugador
        pushDir.y = upwardPush;
        playerRb.AddForce(pushDir * pushForce, ForceMode.Impulse);

        PlayImpactSoundClientRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlayImpactSoundClientRpc()
    {
        if (sonidoImpacto != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoImpacto);
            }
        }
    }
}
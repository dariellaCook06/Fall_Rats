using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlatformMoveH : NetworkBehaviour
{
    public float spinSpeed = 180f;
    public bool invertDirection = false;

    private Rigidbody rb;
    private readonly List<Rigidbody> playersOnTop = new List<Rigidbody>();

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Limpiamos la lista de jugadores
        playersOnTop.Clear();

        // Configuramos el Rigidbody para moverlo desde el servidor
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos la lista al desaparecer de la red
        playersOnTop.Clear();
    }

    private void FixedUpdate()
    {
        // Comprobamos que exista el Rigidbody
        if (rb == null) return;

        // Comprobamos que solo el servidor controle el giro en red
        // Si no hay sesión de red, permitimos probarlo en local
        if (IsSpawned && !IsServer) return;

        // Calculamos la dirección y el giro
        float dir = invertDirection ? -1f : 1f;
        Quaternion step = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
        Vector3 pivot = rb.position;

        // Giramos la plataforma
        rb.MoveRotation(rb.rotation * step);

        // Movemos también a los jugadores que están encima
        for (int i = playersOnTop.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnTop[i];

            // Eliminamos los jugadores que ya no existen
            if (playerRb == null)
            {
                playersOnTop.RemoveAt(i);
                continue;
            }

            // No movemos jugadores con Rigidbody cinemático
            if (playerRb.isKinematic) continue;

            // Calculamos la nueva posición del jugador según el giro
            Vector3 offset = playerRb.position - pivot;
            Vector3 targetPos = pivot + (step * offset);
            targetPos.y = playerRb.position.y;

            PlayerController player = playerRb.GetComponent<PlayerController>();
            if (player == null) continue;

            // Aplicamos el movimiento al jugador
            player.AddPlatformVelocity((targetPos - playerRb.position) / Time.fixedDeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos que sea el servidor y que sea un jugador
        if (IsSpawned && !IsServer) return;
        if (!collision.gameObject.CompareTag("Player")) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null
            ? collision.rigidbody
            : collision.collider.GetComponentInParent<Rigidbody>();

        if (playerRb == null) return;

        // Comprobamos si el jugador ha pisado la parte superior
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                // Añadimos al jugador si todavía no está en la lista
                if (!playersOnTop.Contains(playerRb))
                {
                    playersOnTop.Add(playerRb);
                }
                break;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Comprobamos que solo el servidor gestione la salida
        if (IsSpawned && !IsServer) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null
            ? collision.rigidbody
            : collision.collider.GetComponentInParent<Rigidbody>();

        // Quitamos al jugador de la lista
        if (playerRb != null)
        {
            playersOnTop.Remove(playerRb);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void SetSpinServerRpc(float newSpeed)
    {
        // Comprobamos que la llamada se ejecute en el servidor
        if (!IsServer) return;

        // Actualizamos la velocidad del giro
        spinSpeed = newSpeed;

        // Avisamos a los clientes del cambio
        SpinChangedClientRpc(spinSpeed);
    }

    [ClientRpc]
    private void SpinChangedClientRpc(float currentSpeed)
    {
        // Mostramos la nueva velocidad del giro
        Debug.Log($"Giro horizontal a {currentSpeed}");
    }
}

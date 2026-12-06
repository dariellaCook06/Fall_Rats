using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CubeH : NetworkBehaviour
{
    public float speed = 180f;
    public Vector3 upAxis = Vector3.up;
    public bool invertDirection = false;

    private Rigidbody rb;
    private readonly List<Rigidbody> playersOnPlatform = new List<Rigidbody>();

    private void Awake()
    {
        // Buscamos el Rigidbody del objeto
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Limpiamos la lista de jugadores
        playersOnPlatform.Clear();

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
        playersOnPlatform.Clear();
    }

    private void FixedUpdate()
    {
        // Comprobamos que solo el servidor controle el giro
        if (!IsServer || rb == null) return;

        // Calculamos la dirección y el eje de giro
        float dir = invertDirection ? -1f : 1f;
        Vector3 rotAxis = upAxis.sqrMagnitude > 0.0001f ? upAxis.normalized : Vector3.up;

        // Calculamos la rotación que se aplicará
        Quaternion rotStep = Quaternion.AngleAxis(speed * dir * Time.fixedDeltaTime, rotAxis);
        Vector3 pivot = rb.position;

        // Giramos la plataforma
        rb.MoveRotation(rb.rotation * rotStep);

        // Movemos a los jugadores para que sigan el giro
        for (int i = playersOnPlatform.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnPlatform[i];

            // Eliminamos los jugadores que ya no existen
            if (playerRb == null)
            {
                playersOnPlatform.RemoveAt(i);
                continue;
            }

            // No movemos jugadores con Rigidbody cinemático
            if (playerRb.isKinematic) continue;

            // Calculamos la nueva posición del jugador
            Vector3 offset = playerRb.position - pivot;
            Vector3 targetPos = pivot + (rotStep * offset);
            targetPos.y = playerRb.position.y;

            PlayerController player = playerRb.GetComponent<PlayerController>();
            if (player == null) continue;

            // Aplicamos el movimiento
            player.AddPlatformVelocity((targetPos - playerRb.position) / Time.fixedDeltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos que sea el servidor y que la colisión sea con un jugador
        if (!IsServer || !collision.gameObject.CompareTag("Player")) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null ? collision.rigidbody : collision.collider.GetComponentInParent<Rigidbody>();

        if (playerRb == null) return;

        // Comprobamos si el jugador ha pisado la parte superior
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                // Añadimos al jugador si todavía no está en la lista
                if (!playersOnPlatform.Contains(playerRb))
                {
                    playersOnPlatform.Add(playerRb);
                }
                break;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Comprobamos que solo el servidor gestione la salida
        if (!IsServer) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null ? collision.rigidbody : collision.collider.GetComponentInParent<Rigidbody>();

        // Quitamos al jugador de la lista
        if (playerRb != null)
        {
            playersOnPlatform.Remove(playerRb);
        }
    }
}

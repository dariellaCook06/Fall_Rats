using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlatformMove : NetworkBehaviour
{
    public float speed = 2f;
    public float radius = 3f;

    private Rigidbody rb;
    private Vector3 centerPos;
    private float angle;
    private readonly List<Rigidbody> playersOnTop = new List<Rigidbody>();

    private void Awake()
    {
        // Buscamos el Rigidbody y guardamos la posición inicial
        rb = GetComponent<Rigidbody>();
        centerPos = rb != null ? rb.position : transform.position;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos los valores y limpiamos la lista
        angle = 0f;
        playersOnTop.Clear();

        // Configuramos el Rigidbody para moverlo manualmente
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            centerPos = rb.position;
        }
        else centerPos = transform.position;
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Reiniciamos los valores al desaparecer de la red
        angle = 0f;
        playersOnTop.Clear();
    }

    private void FixedUpdate()
    {
        // Comprobamos que exista el Rigidbody
        if (rb == null) return;

        // Comprobamos que solo el servidor controle el movimiento en red
        bool haySesionDeRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (haySesionDeRed && IsSpawned && !IsServer) return;

        // Calculamos el ángulo y la nueva posición de la plataforma
        angle += speed * Time.fixedDeltaTime;

        float x = centerPos.x + Mathf.Cos(angle) * radius;
        float z = centerPos.z + Mathf.Sin(angle) * radius;
        Vector3 targetPos = new Vector3(x, centerPos.y, z);

        // Calculamos el desplazamiento y la velocidad de la plataforma
        Vector3 deltaMove = targetPos - rb.position;
        Vector3 platformVelocity = deltaMove / Time.fixedDeltaTime;

        // Movemos la plataforma a la nueva posición
        rb.MovePosition(targetPos);

        // Comprobamos si la plataforma ha realizado un desplazamiento inicial grande
        bool saltoInicial = deltaMove.magnitude > radius * 0.5f;

        // Aplicamos el movimiento de la plataforma a los jugadores que están encima
        for (int i = playersOnTop.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnTop[i];

            // Eliminamos los jugadores que ya no existen
            if (playerRb == null) { playersOnTop.RemoveAt(i); continue; }

            // Comprobamos si el jugador puede recibir el movimiento
            if (playerRb.isKinematic) continue;
            if (playerRb.linearVelocity.y > 0.2f) continue;
            if (saltoInicial) continue;

            // Sumamos la velocidad de la plataforma a la del jugador
            Vector3 v = playerRb.linearVelocity;
            playerRb.linearVelocity = new Vector3(
                v.x + platformVelocity.x,
                v.y,
                v.z + platformVelocity.z);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos que solo el servidor gestione las colisiones en red
        bool haySesionDeRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (haySesionDeRed && IsSpawned && !IsServer) return;

        // Comprobamos que el objeto sea un jugador
        if (!collision.gameObject.CompareTag("Player")) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null
            ? collision.rigidbody
            : collision.collider.GetComponentInParent<Rigidbody>();

        if (playerRb == null) return;

        // Comprobamos si el jugador está pisando la parte superior
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                // Añadimos al jugador si todavía no está en la lista
                if (!playersOnTop.Contains(playerRb)) playersOnTop.Add(playerRb);
                break;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Comprobamos que solo el servidor gestione la salida en red
        bool haySesionDeRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (haySesionDeRed && IsSpawned && !IsServer) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody != null
            ? collision.rigidbody
            : collision.collider.GetComponentInParent<Rigidbody>();

        // Quitamos al jugador de la lista cuando deja la plataforma
        if (playerRb != null) playersOnTop.Remove(playerRb);
    }
}
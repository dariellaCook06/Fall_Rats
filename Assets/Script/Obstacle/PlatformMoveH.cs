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

        // Configuramos el Rigidbody para girar la plataforma manualmente
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos la lista de jugadores
        playersOnTop.Clear();
    }

    private void FixedUpdate()
    {
        // Sin Rigidbody no hay nada que girar
        if (rb == null)
        {
            return;
        }

        // En una partida de red solo gira el servidor.
        // Si estamos probando en el editor sin iniciar Host (o el objeto todavia no esta spawneado),
        // giramos en local para poder verlo funcionar.
        bool haySesionDeRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (haySesionDeRed && IsSpawned && !IsServer)
        {
            return;
        }

        // Indicamos el sentido del giro
        float dir = 1f;
        if (invertDirection)
        {
            dir = -1f;
        }

        // Calculamos el giro de la plataforma
        Quaternion step = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
        Vector3 pivot = rb.position;

        // Giramos la plataforma
        rb.MoveRotation(rb.rotation * step);

        // Recorremos los jugadores que están encima de la plataforma
        for (int i = playersOnTop.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnTop[i];

            // Comprobamos si el jugador sigue existiendo
            if (playerRb == null)
            {
                playersOnTop.RemoveAt(i);
                continue;
            }

            // Comprobamos si el Rigidbody permite el movimiento
            if (playerRb.isKinematic)
            {
                continue;
            }

            // Calculamos la nueva posición del jugador según el giro
            Vector3 offset = playerRb.position - pivot;
            Vector3 targetPos = pivot + (step * offset);
            targetPos.y = playerRb.position.y;

            // Movemos al jugador junto con la plataforma
            playerRb.MovePosition(targetPos);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si somos el servidor y si hemos tocado un jugador
        if (!IsServer || !collision.gameObject.CompareTag("Player"))
        {
            return;
        }

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.rigidbody;
        if (playerRb == null)
        {
            return;
        }

        // Comprobamos si el contacto se ha producido por la parte superior
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                // Añadimos al jugador a la lista si todavía no está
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
        // Comprobamos si somos el servidor y tenemos el Rigidbody del jugador
        if (!IsServer || collision.rigidbody == null)
        {
            return;
        }

        // Quitamos al jugador de la lista
        playersOnTop.Remove(collision.rigidbody);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SetSpinServerRpc(float newSpeed)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Actualizamos la velocidad del giro y avisamos a los clientes
        spinSpeed = newSpeed;
        SpinChangedClientRpc(spinSpeed);
    }

    [ClientRpc]
    private void SpinChangedClientRpc(float currentSpeed)
    {
        // Mostramos la velocidad actual del giro
        Debug.Log($"Giro horizontal a {currentSpeed}");
    }
}
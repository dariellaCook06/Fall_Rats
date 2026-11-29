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

        // Configuramos el Rigidbody para girar el objeto manualmente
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
        playersOnPlatform.Clear();
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor y tenemos el Rigidbody
        if (!IsServer || rb == null)
        {
            return;
        }

        // Indicamos el sentido del giro
        float dir = 1f;
        if (invertDirection)
        {
            dir = -1f;
        }

        // Calculamos el eje de giro
        Vector3 rotAx = Vector3.up;
        if (upAxis.sqrMagnitude > 0.0001f)
        {
            rotAx = upAxis.normalized;
        }

        // Calculamos el giro y guardamos el punto central
        Quaternion rotStep = Quaternion.AngleAxis(speed * dir * Time.fixedDeltaTime, rotAx);
        Vector3 pivot = rb.position;

        // Giramos el objeto
        rb.MoveRotation(rb.rotation * rotStep);

        // Recorremos los jugadores que están encima de la plataforma
        for (int i = playersOnPlatform.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnPlatform[i];

            // Comprobamos si el jugador sigue existiendo
            if (playerRb == null)
            {
                playersOnTopRemoveAt(i);
                continue;
            }

            // Comprobamos si el Rigidbody permite el movimiento
            if (playerRb.isKinematic)
            {
                continue;
            }

            // Calculamos la nueva posición del jugador según el giro
            Vector3 offset = playerRb.position - pivot;
            Vector3 targetPos = pivot + (rotStep * offset);
            targetPos.y = playerRb.position.y;

            // Movemos al jugador junto con la plataforma
            playerRb.MovePosition(targetPos);
        }
    }

    private void playersOnTopRemoveAt(int index)
    {
        // Quitamos al jugador de la lista
        playersOnPlatform.RemoveAt(index);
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
        // Comprobamos si somos el servidor y tenemos el Rigidbody del jugador
        if (!IsServer || collision.rigidbody == null)
        {
            return;
        }

        // Quitamos al jugador de la lista
        playersOnPlatform.Remove(collision.rigidbody);
    }
}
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
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();

        // Guardamos la posición inicial de la plataforma
        if (rb != null)
        {
            centerPos = rb.position;
        }
        else
        {
            centerPos = transform.position;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos el ángulo y limpiamos la lista de jugadores
        angle = 0f;
        playersOnTop.Clear();

        // Configuramos el Rigidbody y guardamos la posición central
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            centerPos = rb.position;
        }
        else
        {
            centerPos = transform.position;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Reiniciamos el ángulo y limpiamos la lista de jugadores
        angle = 0f;
        playersOnTop.Clear();
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor y tenemos el Rigidbody
        if (!IsServer || rb == null)
        {
            return;
        }

        // Actualizamos el ángulo del movimiento
        angle += speed * Time.fixedDeltaTime;

        // Calculamos la nueva posición de la plataforma en círculo
        float x = centerPos.x + Mathf.Cos(angle) * radius;
        float z = centerPos.z + Mathf.Sin(angle) * radius;
        Vector3 targetPos = new Vector3(x, centerPos.y, z);

        // Calculamos el desplazamiento y movemos la plataforma
        Vector3 deltaMove = targetPos - rb.position;
        rb.MovePosition(targetPos);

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

            // Movemos al jugador junto con la plataforma
            playerRb.MovePosition(playerRb.position + deltaMove);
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
}
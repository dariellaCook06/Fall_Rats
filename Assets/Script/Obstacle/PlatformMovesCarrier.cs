using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Pon este script en el GameObject PADRE (PlatformMoves).
/// En ESE MISMO objeto deben estar el NetworkObject y el Rigidbody (kinematic).
/// El hijo "PlatformMove" queda solo como cubo visual (sin script, sin NetworkObject,
/// sin Rigidbody y sin BoxCollider).
/// Los únicos colliders son los de las cápsulas: como son hijas del Rigidbody del
/// padre, forman un collider compuesto y este script recibe sus colisiones igual.
///
/// IMPORTANTE: deja el padre centrado en el cubo visual (posición del hijo),
/// así rb.position es el centro real de giro y el código funciona sin pivotes extra.
/// </summary>
public class PlatformMovesCarrier : NetworkBehaviour
{
    public enum MoveMode
    {
        Rotate,   // igual que PlatformMoveH: gira sobre sí misma
        Circle,   // igual que PlatformMove: va en círculo
        PingPong  // igual que PlatformMoveRL: va y viene entre pointA y pointB
    }

    [Header("Movimiento")]
    public MoveMode mode = MoveMode.Rotate;

    [Tooltip("Solo Rotate: grados por segundo")]
    public float spinSpeed = 180f;

    [Tooltip("Circle / PingPong: velocidad")]
    public float speed = 2f;

    [Tooltip("Solo Circle: radio")]
    public float radius = 3f;

    [Header("Solo PingPong")]
    public Transform pointA;
    public Transform pointB;

    [Tooltip("Invierte el sentido del giro / avance")]
    public bool invertDirection = false;

    private Rigidbody rb;
    private Vector3 centerPos;
    private float angle;
    private float timer;
    private readonly List<Rigidbody> playersOnTop = new List<Rigidbody>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        centerPos = rb != null ? rb.position : transform.position;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        angle = 0f;
        timer = 0f;
        playersOnTop.Clear();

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

        angle = 0f;
        playersOnTop.Clear();
    }

    private void FixedUpdate()
    {
        // Solo el servidor mueve la plataforma; el NetworkObject replica el transform.
        if (!IsServer || rb == null)
        {
            return;
        }

        Vector3 pivot = rb.position;          // el padre está centrado en el cubo
        Vector3 targetPos = rb.position;
        Quaternion targetRot = rb.rotation;
        Quaternion step = Quaternion.identity;
        Vector3 deltaMove = Vector3.zero;
        float dir = invertDirection ? -1f : 1f;

        switch (mode)
        {
            case MoveMode.Rotate:
                step = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
                targetRot = rb.rotation * step;
                // Al girar alrededor de rb.position la posición no cambia.
                break;

            case MoveMode.Circle:
                angle += speed * dir * Time.fixedDeltaTime;
                targetPos = new Vector3(
                    centerPos.x + Mathf.Cos(angle) * radius,
                    centerPos.y,
                    centerPos.z + Mathf.Sin(angle) * radius);
                deltaMove = targetPos - rb.position;
                break;

            case MoveMode.PingPong:
                if (pointA == null || pointB == null)
                {
                    return;
                }
                timer += Time.fixedDeltaTime * speed;
                float t = Mathf.PingPong(timer, 1f);
                Vector3 from = invertDirection ? pointB.position : pointA.position;
                Vector3 to = invertDirection ? pointA.position : pointB.position;
                targetPos = Vector3.Lerp(from, to, t);
                deltaMove = targetPos - rb.position;
                break;
        }

        rb.MovePosition(targetPos);
        if (mode == MoveMode.Rotate)
        {
            rb.MoveRotation(targetRot);
        }

        // Arrastramos a los jugadores que están tocando las cápsulas.
        for (int i = playersOnTop.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnTop[i];

            if (playerRb == null)
            {
                playersOnTop.RemoveAt(i);
                continue;
            }

            if (playerRb.isKinematic)
            {
                continue;
            }

            if (mode == MoveMode.Rotate)
            {
                Vector3 offset = playerRb.position - pivot;
                Vector3 newPos = pivot + (step * offset);
                newPos.y = playerRb.position.y;   // no meter al jugador dentro del suelo
                playerRb.MovePosition(newPos);
            }
            else
            {
                playerRb.MovePosition(playerRb.position + deltaMove);
            }
        }
    }

    // El callback llega aquí aunque el collider tocado sea el de una cápsula hija,
    // porque las cápsulas forman parte del Rigidbody de este GameObject.
    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer)
        {
            return;
        }

        // collision.rigidbody y collision.gameObject son del OTRO objeto (el jugador).
        Rigidbody playerRb = collision.rigidbody;
        if (playerRb == null || !collision.gameObject.CompareTag("Player"))
        {
            return;
        }

        // Solo lo consideramos "montado" si el contacto es por encima.
        bool onTop = false;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint c = collision.GetContact(i);
            if (c.point.y <= playerRb.position.y && Mathf.Abs(c.normal.y) > 0.2f)
            {
                onTop = true;
                break;
            }
        }

        if (!onTop)
        {
            return;
        }

        if (!playersOnTop.Contains(playerRb))
        {
            playersOnTop.Add(playerRb);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!IsServer || collision.rigidbody == null)
        {
            return;
        }

        playersOnTop.Remove(collision.rigidbody);
    }
}

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlatformMovesCarrier : NetworkBehaviour
{
    public enum MoveMode
    {
        Rotate,
        Circle,
        PingPong
    }

    public MoveMode mode = MoveMode.Rotate;
    public float spinSpeed = 180f;
    public float speed = 2f;
    public float radius = 3f;
    public Transform pointA;
    public Transform pointB;
    public bool invertDirection = false;

    private Rigidbody rb;
    private Vector3 startPos;
    private float angle;
    private float timer;
    private readonly List<Rigidbody> playersOnTop = new List<Rigidbody>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        rb = GetComponent<Rigidbody>();
        startPos = transform.position;

        if (IsServer && rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public void SetSpinSpeed(float newSpinSpeed)
    {
        if (!IsServer) return;
        spinSpeed = Mathf.Max(0f, newSpinSpeed);
    }

    private void FixedUpdate()
    {
        if (!IsServer || rb == null) return;

        float dir = invertDirection ? -1f : 1f;
        Vector3 nextPos = rb.position;
        Quaternion stepRot = Quaternion.identity;

        if (mode == MoveMode.Rotate)
        {
            stepRot = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
            rb.MoveRotation(rb.rotation * stepRot);
        }
        else if (mode == MoveMode.Circle)
        {
            angle += speed * dir * Time.fixedDeltaTime;
            nextPos = new Vector3(
                startPos.x + Mathf.Cos(angle) * radius,
                startPos.y,
                startPos.z + Mathf.Sin(angle) * radius
            );
        }
        else if (mode == MoveMode.PingPong && pointA != null && pointB != null)
        {
            timer += Time.fixedDeltaTime * speed;
            float t = Mathf.PingPong(timer, 1f);
            Vector3 from = invertDirection ? pointB.position : pointA.position;
            Vector3 to = invertDirection ? pointA.position : pointB.position;
            nextPos = Vector3.Lerp(from, to, t);
        }

        Vector3 moveDelta = nextPos - rb.position;
        if (mode != MoveMode.Rotate)
        {
            rb.MovePosition(nextPos);
        }

        for (int i = playersOnTop.Count - 1; i >= 0; i--)
        {
            Rigidbody playerRb = playersOnTop[i];
            if (playerRb == null || playerRb.isKinematic) continue;

            PlayerController player = playerRb.GetComponent<PlayerController>();
            if (player == null) continue;

            if (mode == MoveMode.Rotate)
            {
                Vector3 offset = playerRb.position - rb.position;
                Vector3 rotatedPos = rb.position + (stepRot * offset);
                rotatedPos.y = playerRb.position.y;

                player.AddPlatformVelocity((rotatedPos - playerRb.position) / Time.fixedDeltaTime);
            }
            else
            {
                player.AddPlatformVelocity(moveDelta / Time.fixedDeltaTime);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;

        Rigidbody playerRb = collision.rigidbody != null
            ? collision.rigidbody
            : collision.collider.GetComponentInParent<Rigidbody>();

        if (playerRb == null || !collision.gameObject.CompareTag("Player")) return;

        // Solo contamos al jugador si está encima, no si toca el costado
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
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
        if (!IsServer || collision.rigidbody == null) return;
        playersOnTop.Remove(collision.rigidbody);
    }
}

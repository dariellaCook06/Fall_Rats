using Unity.Netcode;
using UnityEngine;

public class PlatformMoveRL : NetworkBehaviour
{
    [Header("Puntos de movimiento")]
    public Transform pointA;
    public Transform pointB;
    public float speed = 2f;
    public bool invertDirection = false;

    private Rigidbody rb;
    private float timer;
    private Rigidbody playerRb;

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Configuramos el Rigidbody para mover la plataforma manualmente
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Reiniciamos el tiempo y el jugador guardado
        timer = 0f;
        playerRb = null;
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Dejamos de guardar al jugador
        playerRb = null;
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Comprobamos si tenemos todos los objetos necesarios
        if (rb == null || pointA == null || pointB == null)
        {
            return;
        }

        // Calculamos el movimiento entre los dos puntos
        timer += Time.fixedDeltaTime * speed;
        float t = Mathf.PingPong(timer, 1f);

        // Indicamos el sentido del movimiento
        Vector3 startPos = invertDirection ? pointB.position : pointA.position;
        Vector3 endPos = invertDirection ? pointA.position : pointB.position;

        // Calculamos la nueva posición y el desplazamiento de la plataforma
        Vector3 nextPos = Vector3.Lerp(startPos, endPos, t);
        Vector3 moveDelta = nextPos - rb.position;

        // Movemos la plataforma
        rb.MovePosition(nextPos);

        // Movemos al jugador junto con la plataforma
        if (playerRb != null && !playerRb.isKinematic)
        {
            PlayerController player = playerRb.GetComponent<PlayerController>();
            if (player != null)
            {
                player.AddPlatformVelocity(moveDelta / Time.fixedDeltaTime);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos el controlador del jugador que ha tocado la plataforma
        PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            // Guardamos el Rigidbody del jugador
            playerRb = player.GetComponent<Rigidbody>();
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos el controlador del jugador que ha salido de la plataforma
        PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
        if (player != null && player.GetComponent<Rigidbody>() == playerRb)
        {
            // Dejamos de guardar al jugador
            playerRb = null;
        }
    }
}

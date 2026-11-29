using Unity.Netcode;
using UnityEngine;

public class PlatformUpDowen : NetworkBehaviour
{
    public float speed = 0.5f;
    public float topY = 656.8f;
    public float bottomY = 654.1f;

    private Rigidbody rb;
    private float timer;

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos el tiempo
        timer = 0f;

        // Configuramos el Rigidbody para mover la plataforma manualmente
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Reiniciamos el tiempo al salir de la red
        timer = 0f;
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor y tenemos el Rigidbody
        if (!IsServer || rb == null)
        {
            return;
        }

        // Calculamos el movimiento de subida y bajada
        timer += Time.fixedDeltaTime * speed;
        float t = Mathf.PingPong(timer, 1f);
        float targetY = Mathf.Lerp(bottomY, topY, t);

        // Calculamos la nueva posición de la plataforma
        Vector3 newPosition = new Vector3(rb.position.x, targetY, rb.position.z);

        // Movemos la plataforma a la nueva posición
        rb.MovePosition(newPosition);
    }
}
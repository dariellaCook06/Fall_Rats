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

        // Reiniciamos el temporizador
        timer = 0f;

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

        // Reiniciamos el temporizador al desaparecer de la red
        timer = 0f;
    }

    private void FixedUpdate()
    {
        // Comprobamos que solo el servidor controle el movimiento
        if (!IsServer || rb == null) return;

        // Calculamos el avance del movimiento
        timer += Time.fixedDeltaTime * speed;
        float t = Mathf.PingPong(timer, 1f);

        // Calculamos la altura actual de la plataforma
        float targetY = Mathf.Lerp(bottomY, topY, t);

        // Aplicamos la nueva posición
        Vector3 newPosition = new Vector3(rb.position.x, targetY, rb.position.z);
        rb.MovePosition(newPosition);
    }
}
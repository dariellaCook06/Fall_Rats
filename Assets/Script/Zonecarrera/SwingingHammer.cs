
using Unity.Netcode;
using UnityEngine;

public class SwingingHammer : NetworkBehaviour
{
    [Header("Giro horizontal")]
    public float spinSpeed = 180f;
    public bool invertDirection = false;

    [Header("Golpe")]
    public bool canHitPlayers = true;
    public float pushForce = 12f;
    public float upwardPush = 0.35f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Configuramos el Rigidbody como cinemático para moverlo desde el servidor
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private bool CanRunServerLogic()
    {
        // Comprobamos si hay una sesión de red activa
        bool hasNetworkSession = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (!hasNetworkSession || !IsSpawned)
        {
            return true;
        }

        // Indicamos que solo el servidor puede ejecutar la lógica en red
        return IsServer;
    }

    private void FixedUpdate()
    {
        if (rb == null || !CanRunServerLogic()) return;

        // Indicamos la dirección del giro
        float dir = invertDirection ? -1f : 1f;

        // Calculamos el giro horizontal sobre el eje Y
        Quaternion step = Quaternion.Euler(0f, spinSpeed * dir * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * step);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si el martillo puede golpear al jugador
        if (!canHitPlayers || !CanRunServerLogic()) return;

        // Buscamos el Rigidbody del jugador
        Rigidbody playerRb = collision.collider.GetComponentInParent<Rigidbody>();
        if (playerRb == null || playerRb.isKinematic) return;

        // Calculamos la dirección del empujón
        Vector3 pushDir = collision.transform.position - transform.position;
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude > 0.0001f)
        {
            pushDir.Normalize();
        }
        pushDir.y = upwardPush;

        // Aplicamos el empujón al jugador
        playerRb.AddForce(pushDir * pushForce, ForceMode.Impulse);
    }
}

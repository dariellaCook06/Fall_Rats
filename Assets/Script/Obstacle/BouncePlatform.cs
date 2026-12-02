using Unity.Netcode;
using UnityEngine;

public class BouncePlatform : NetworkBehaviour
{
    public float bounceForce = 12f;

    private Rigidbody rb;

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Configuramos la plataforma para mantenerla fija
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos que solo el servidor gestione el rebote
        if (!IsServer) return;

        // Buscamos el controlador del jugador
        PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // Buscamos los componentes del jugador
        NetworkObject playerNetObj = player.GetComponent<NetworkObject>();
        Rigidbody playerRb = player.GetComponent<Rigidbody>();

        // Comprobamos que el jugador tenga los componentes necesarios
        if (playerNetObj == null || !playerNetObj.IsSpawned || playerRb == null || playerRb.isKinematic)
        {
            return;
        }

        // Aplicamos el impulso hacia arriba
        playerRb.AddForce(Vector3.up * bounceForce, ForceMode.Impulse);

        // Avisamos a los clientes de que se ha producido el rebote
        BounceClientRpc(playerNetObj.OwnerClientId);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void BounceClientRpc(ulong clientId)
    {
        // Mostramos el jugador que ha rebotado
        Debug.Log($"[RED] Rebote del jugador {clientId}");
    }
}
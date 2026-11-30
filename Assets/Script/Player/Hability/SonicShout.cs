using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Al pulsar E: enciende el visual del grito en todos los clientes y,
/// en el servidor, empuja con fuerza todo lo que tenga Rigidbody dentro del radio.
/// </summary>
public class SonicShout : NetworkBehaviour
{
    [Tooltip("Cuánto tiempo dura el grito y se ve el efecto")]
    public float duration = 3f;

    [Tooltip("Radio del empuje")]
    public float radius = 5f;

    [Tooltip("Fuerza aplicada a cada objeto")]
    public float pushForce = 20f;

    [Tooltip("Arrastra aquí el objeto visual (ShoutVisual)")]
    public GameObject shoutAreaVisual;

    private float timer;

    private void Update()
    {
        // Solo el jugador local puede activarlo
        if (!IsOwner || Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ShoutServerRpc();
        }
    }

    [ServerRpc]
    private void ShoutServerRpc()
    {
        // Si ya está activo, no lo reiniciamos
        if (timer > 0f) return;

        timer = duration;
        SetVisualClientRpc(true);
    }

    [ClientRpc]
    private void SetVisualClientRpc(bool active)
    {
        if (shoutAreaVisual != null)
        {
            shoutAreaVisual.SetActive(active);
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer || timer <= 0f) return;

        timer -= Time.fixedDeltaTime;

        if (timer <= 0f)
        {
            SetVisualClientRpc(false);
        }

        // Empujamos todo lo que tenga Rigidbody dentro del radio.
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);

        Rigidbody ownRb = GetComponent<Rigidbody>();

        foreach (Collider hit in hits)
        {
            Rigidbody targetRb = hit.attachedRigidbody;

            // No empujar al que grita
            if (targetRb == null || targetRb.isKinematic || targetRb == ownRb) continue;

            Vector3 dir = (targetRb.position - transform.position).normalized;
            targetRb.AddForce(dir * pushForce, ForceMode.Force);
        }
    }
}

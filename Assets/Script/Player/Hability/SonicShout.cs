using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class SonicShout : NetworkBehaviour
{
    [SerializeField] private float duration = 3f;
    [SerializeField] private float radius = 5f;
    [SerializeField] private float pushForce = 8f;
    [SerializeField] private GameObject shoutVisual;

    private float timer;

    private void Awake()
    {
        // Desactivamos el efecto visual al iniciar
        if (shoutVisual != null)
        {
            shoutVisual.SetActive(false);
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas
        StopAllCoroutines();

        // Desactivamos el efecto visual
        if (shoutVisual != null)
        {
            shoutVisual.SetActive(false);
        }
    }

    private void Update()
    {
        // Comprobamos si somos el jugador local
        if (!IsOwner || Keyboard.current == null) return;

        // Comprobamos si hemos pulsado la tecla E
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ShoutServerRpc();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void ShoutServerRpc()
    {
        // Comprobamos si podemos realizar el grito
        if (!IsServer || timer > 0f) return;

        // Iniciamos el tiempo del efecto
        timer = duration;
        ShoutEffectClientRpc();
    }

    [ClientRpc]
    private void ShoutEffectClientRpc()
    {
        // Iniciamos el efecto visual del grito
        StartCoroutine(ShowShoutVisual());
    }

    private IEnumerator ShowShoutVisual()
    {
        // Activamos el efecto visual
        if (shoutVisual != null)
        {
            shoutVisual.SetActive(true);
        }

        // Esperamos el tiempo indicado
        yield return new WaitForSeconds(duration);

        // Desactivamos el efecto visual
        if (shoutVisual != null)
        {
            shoutVisual.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        // Comprobamos si el efecto está activo en el servidor
        if (!IsServer || timer <= 0f) return;

        // Actualizamos el tiempo del efecto
        timer -= Time.fixedDeltaTime;

        // Buscamos los objetos que están dentro del radio
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);

        // Recorremos los objetos encontrados
        foreach (Collider hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            // Buscamos el Rigidbody del objeto
            Rigidbody targetRb = hit.attachedRigidbody;
            if (targetRb == null || targetRb.isKinematic) continue;

            // Calculamos la dirección y aplicamos la fuerza
            Vector3 dir = (targetRb.position - transform.position).normalized;
            targetRb.AddForce(dir * pushForce, ForceMode.Force);
        }
    }
}
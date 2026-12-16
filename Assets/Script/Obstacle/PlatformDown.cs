using Unity.Netcode;
using UnityEngine;

public class PlatformDown : NetworkBehaviour
{
    public float disappearDelay = 0.6f;

    // Guardamos si la plataforma está activa y si está contando el tiempo
    private readonly NetworkVariable<bool> isActive = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly NetworkVariable<bool> isCountingDown = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float timer;
    private Renderer rend;
    private Collider col;

    private void Awake()
    {
        // Buscamos el Renderer y el Collider de la plataforma
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos el tiempo
        timer = 0f;

        // Activamos la plataforma y detenemos la cuenta atrás en el servidor
        if (IsServer)
        {
            isActive.Value = true;
            isCountingDown.Value = false;
        }

        // Nos suscribimos al cambio de estado de la plataforma
        isActive.OnValueChanged += OnActiveChanged;
        ApplyActive(isActive.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Dejamos de escuchar los cambios de estado y reiniciamos el tiempo
        isActive.OnValueChanged -= OnActiveChanged;
        timer = 0f;

        // Detenemos la cuenta atrás en el servidor
        if (IsServer)
        {
            isCountingDown.Value = false;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si la plataforma está activa y no está contando el tiempo
        if (!isActive.Value || isCountingDown.Value)
        {
            return;
        }

        // Comprobamos si hemos tocado a un jugador
        if (collision.gameObject.GetComponentInParent<PlayerController>() == null)
        {
            return;
        }

        // Solo iniciamos la cuenta atrás si el jugador está encima, no si toca el costado
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                StartCountdownServerRpc();
                break;
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void StartCountdownServerRpc()
    {
        // Comprobamos si podemos iniciar la cuenta atrás
        if (!isActive.Value || isCountingDown.Value)
        {
            return;
        }

        // Iniciamos el tiempo para desactivar la plataforma
        timer = disappearDelay;
        isCountingDown.Value = true;
    }

    private void Update()
    {
        // Comprobamos si somos el servidor y la cuenta atrás está activa
        if (!IsServer || !isCountingDown.Value || !isActive.Value)
        {
            return;
        }

        // Actualizamos el tiempo restante
        timer -= Time.deltaTime;

        // Desactivamos la plataforma cuando termina el tiempo
        if (timer <= 0f)
        {
            isCountingDown.Value = false;
            isActive.Value = false;
        }
    }

    private void OnActiveChanged(bool previousValue, bool newValue)
    {
        // Actualizamos el estado de la plataforma
        ApplyActive(newValue);
    }

    private void ApplyActive(bool active)
    {
        // Activamos o desactivamos el Renderer
        if (rend != null)
        {
            rend.enabled = active;
        }

        // Activamos o desactivamos el Collider
        if (col != null)
        {
            col.enabled = active;
        }
    }
}
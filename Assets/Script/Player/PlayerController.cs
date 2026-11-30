using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    // Referencia al Rigidbody para físicas y movimiento
    private Rigidbody rb;

    // Velocidad de desplazamiento del jugador
    public float speed = 5f;

    // Fuerza del salto
    public float jumpForce = 6f;

    // Distancia para comprobar si el jugador está tocando el suelo
    public float groundCheckDistance = 1.15f;

    // Multiplicador de gravedad al caer para que el salto se sienta más ágil
    public float fallGravityMultiplier = 1.6f;

    // Pequeño margen (en segundos) para recordar una pulsación de salto justo antes de tocar el suelo
    public float jumpBufferTime = 0.15f;

    public Camera playerCamera;

    private Vector3 moveDirection;

    // Temporizador interno del buffer de salto en el servidor
    private float jumpBufferCounter;

    // Sonido del salto
    private AudioSource jumpSound;

    // Puntos acumulados del jugador sincronizados en red 
    public NetworkVariable<int> points = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<int> teamId = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<FixedString32Bytes> playerName = new NetworkVariable<FixedString32Bytes>("Jugador", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // El dueño pide al servidor que guarde su nombre
    [ServerRpc]
    public void SetPlayerNameServerRpc(FixedString32Bytes newName)
    {
        playerName.Value = newName;
    }

    // Suma puntos de forma segura desde el servidor
    public void AddPoints(int amount)
    {
        if (!IsServer)
        {
            return;
        }

        Debug.Log($"[PUNTOS] client={OwnerClientId} +{amount} | {points.Value} -> {points.Value + amount}");

        points.Value += amount;
    }

    // Reinicia los puntos SOLO al empezar una partida nueva.
    public void ResetPoints()
    {
        if (!IsServer)
        {
            return;
        }

        Debug.Log($"[RESET] client={OwnerClientId} | {points.Value} -> 0");
        points.Value = 0;
    }

    private void Awake()
    {
        // Obtenemos los componentes del jugador
        rb = GetComponent<Rigidbody>();
        jumpSound = GetComponent<AudioSource>();

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // En el servidor el Rigidbody simula físicas; en clientes es cinemático
        if (rb != null)
        {
            rb.isKinematic = !IsServer;
        }
    }

    private void Update()
    {
        // Solo el jugador dueño lee sus propias teclas
        if (!IsOwner)
        {
            return;
        }

        float h = 0f;
        float v = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                h -= 1f;
            }

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                h += 1f;
            }

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            {
                v -= 1f;
            }

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            {
                v += 1f;
            }
        }

        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;

        if (playerCamera != null)
        {
            camForward = playerCamera.transform.forward;
            camRight = playerCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;

            if (camForward.sqrMagnitude > 0.0001f)
            {
                camForward.Normalize();
            }

            if (camRight.sqrMagnitude > 0.0001f)
            {
                camRight.Normalize();
            }
        }

        Vector3 dir = camForward * v + camRight * h;
        if (dir.magnitude > 1f)
        {
            dir.Normalize();
        }

        // Enviamos la dirección relativa a la cámara al servidor
        SubmitInputServerRpc(dir);

        // Si pulsa Espacio, pedimos al servidor validar el salto
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            JumpServerRpc();
        }
    }

    [ServerRpc]
    private void SubmitInputServerRpc(Vector3 dir)
    {
        // El servidor guarda la dirección recibida del cliente
        if (dir.magnitude > 1f)
        {
            dir.Normalize();
        }

        moveDirection = dir;
    }

    [ServerRpc]
    private void JumpServerRpc()
    {
        // Guardamos una pequeña ventana de buffer para que el salto se sienta más reactivo
        jumpBufferCounter = jumpBufferTime;

        // Intentamos ejecutar el salto si ya está en el suelo
        TryExecuteJump();
    }

    // Comprueba de forma más estable si el jugador está tocando el suelo
    private bool IsGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        return Physics.SphereCast(origin, 0.25f, Vector3.down, out _, groundCheckDistance, ~0, QueryTriggerInteraction.Ignore);
    }

    // Valida y aplica el salto exclusivamente en el servidor
    private void TryExecuteJump()
    {
        if (jumpBufferCounter <= 0f || rb == null)
        {
            return;
        }

        // Comprobamos si toca el suelo antes de aplicar la fuerza del salto
        if (!IsGrounded())
        {
            return;
        }

        // Consumimos el buffer y limpiamos velocidad vertical previa para que cada salto sea consistente
        jumpBufferCounter = 0f;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // Avisamos a los clientes para que suene el AudioSource
        PlayJumpSoundClientRpc();
    }

    [ClientRpc]
    private void PlayJumpSoundClientRpc()
    {
        if (jumpSound != null)
        {
            jumpSound.Play();
        }
    }

    private void FixedUpdate()
    {
        // Solo el servidor aplica la física autoritativa
        if (!IsServer)
        {
            return;
        }

        // Actualizamos el buffer de salto y comprobamos si ahora sí toca el suelo
        if (jumpBufferCounter > 0f)
        {
            jumpBufferCounter -= Time.fixedDeltaTime;
            TryExecuteJump();
        }

        Vector3 targetVelocity = moveDirection * speed;

        // Mantenemos la velocidad vertical y aplicamos X y Z
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);

        // Aplicamos gravedad extra al caer para evitar sensación flotante en el salto
        if (rb.linearVelocity.y < 0f && fallGravityMultiplier > 1f)
        {
            rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
        }

        // Orientamos al jugador hacia la dirección en la que se mueve
        if (moveDirection != Vector3.zero)
        {
            Vector3 lookTarget = transform.position + moveDirection;
            transform.LookAt(lookTarget);
        }

        // Evitamos rotaciones residuales no deseadas
        rb.angularVelocity = Vector3.zero;
    }
}
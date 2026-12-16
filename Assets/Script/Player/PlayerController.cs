using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : NetworkBehaviour
{
    // Referencia al Rigidbody para físicas y movimiento
    private Rigidbody rb;

    // Referencia al Animator del modelo hijo (por ejemplo SK_Cat)
    private Animator animator;

    // Velocidad de desplazamiento del jugador
    public float speed = 5f;

    // Puntos extra de velocidad al correr con Shift
    public float sprintBonus = 3f;

    // Fuerza del salto
    public float jumpForce = 6f;

    // Distancia para comprobar si el jugador está tocando el suelo
    public float groundCheckDistance = 1.35f;

    // Radio de comprobación de suelo para que no falle en bordes o plataformas inclinadas
    public float groundCheckRadius = 0.35f;

    // Multiplicador de gravedad al caer para que el salto se sienta más ágil
    public float fallGravityMultiplier = 1.6f;

    // Pequeño margen (en segundos) para recordar una pulsación de salto justo antes de tocar el suelo
    public float jumpBufferTime = 0.15f;

    public float knockbackDamping = 10f;
    public float maxKnockbackSpeed = 14f;
    public float knockbackControl = 0.35f;
    public float knockbackDuration = 0.25f;

    public Camera playerCamera;

    [Header("Sonidos")]
    public AudioClip sonidoSaltar;
    public AudioClip sonidoCaminar;
    public AudioClip sonidoCorrer;

    private Vector3 moveDirection;
    private bool isSprinting;

    private Vector3 externalVelocity;
    private Vector3 platformVelocity;
    private float knockbackTimer;
    private float inputSendTimer;

    // Velocidad extra por power-up de supervelocidad (solo en el servidor)
    [SerializeField] private float superSpeedBonus = 0f;
    private Coroutine superSpeedRoutine;

    // Temporizador interno del buffer de salto en el servidor
    private float jumpBufferCounter;

    // Sonido del salto y pasos
    private AudioSource jumpSound;
    private AudioSource footstepAudioSource;

    // Estado de animación calculado en el servidor y leído por todos (0 = parado, 0.5 = andar, 1 = correr)
    private NetworkVariable<float> animSpeed = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> animGrounded = new NetworkVariable<bool>(
        true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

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

        points.Value += amount;
    }

    // Reinicia los puntos SOLO al empezar una partida nueva
    public void ResetPoints()
    {
        if (!IsServer)
        {
            return;
        }

        points.Value = 0;
    }

    // Activa la supervelocidad durante unos segundos en el servidor
    public void ActivateSuperSpeed(float bonus, float duration)
    {
        if (!IsServer || SceneManager.GetActiveScene().name != "FallCarrera")
        {
            return;
        }

        superSpeedBonus = bonus;

        if (superSpeedRoutine != null)
        {
            StopCoroutine(superSpeedRoutine);
        }

        superSpeedRoutine = StartCoroutine(SuperSpeedTimer(duration));
    }

    private IEnumerator SuperSpeedTimer(float duration)
    {
        yield return new WaitForSeconds(duration);
        superSpeedBonus = 0f;
        superSpeedRoutine = null;
    }

    private void Awake()
    {
        // Obtenemos los componentes del jugador
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        jumpSound = GetComponent<AudioSource>();

        AudioSource[] sources = GetComponents<AudioSource>();
        if (sources.Length > 1)
        {
            footstepAudioSource = sources[1];
        }
        else if (jumpSound != null)
        {
            footstepAudioSource = gameObject.AddComponent<AudioSource>();
            footstepAudioSource.playOnAwake = false;
            footstepAudioSource.spatialBlend = jumpSound.spatialBlend;
            footstepAudioSource.minDistance = jumpSound.minDistance;
            footstepAudioSource.maxDistance = jumpSound.maxDistance;
            footstepAudioSource.rolloffMode = jumpSound.rolloffMode;
            footstepAudioSource.volume = jumpSound.volume;
        }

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

        if (IsServer)
        {
            animSpeed.Value = 0f;
            animGrounded.Value = true;
        }

        ResetExternalVelocity();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        if (superSpeedRoutine != null)
        {
            StopCoroutine(superSpeedRoutine);
            superSpeedRoutine = null;
        }

        superSpeedBonus = 0f;
        ResetExternalVelocity();

        if (footstepAudioSource != null && footstepAudioSource.isPlaying)
        {
            footstepAudioSource.Stop();
        }
    }

    private void Update()
    {
        // Todos los jugadores (host y clientes) actualizan el Animator con los valores sincronizados
        if (animator != null)
        {
            animator.SetFloat("Speed", animSpeed.Value);
            animator.SetBool("Grounded", animGrounded.Value);
        }

        UpdateMovementAudio();

        // Solo el jugador dueño lee sus propias teclas
        if (!IsOwner)
        {
            return;
        }

        float h = 0f;
        float v = 0f;
        bool wantsSprint = false;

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

            wantsSprint = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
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

        // Enviamos la dirección y si quiere correr al servidor
        inputSendTimer -= Time.deltaTime;
        if (inputSendTimer <= 0f)
        {
            inputSendTimer = 1f / 30f;
            SubmitInputServerRpc(dir, wantsSprint);
        }

        // Si pulsa Espacio, pedimos al servidor validar el salto
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            JumpServerRpc();
        }

        // Si suelta Espacio mientras sube, el salto se corta y sale más bajo
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            ReleaseJumpServerRpc();
        }
    }

    private void UpdateMovementAudio()
    {
        if (footstepAudioSource == null)
        {
            return;
        }

        bool grounded = animGrounded.Value;
        float speedVal = animSpeed.Value;

        AudioClip targetClip = null;
        if (grounded && speedVal > 0.05f)
        {
            targetClip = speedVal >= 0.75f ? sonidoCorrer : sonidoCaminar;
        }

        if (targetClip == null)
        {
            if (footstepAudioSource.isPlaying)
            {
                footstepAudioSource.Stop();
            }
            return;
        }

        if (footstepAudioSource.clip != targetClip || !footstepAudioSource.isPlaying)
        {
            footstepAudioSource.clip = targetClip;
            footstepAudioSource.loop = true;
            footstepAudioSource.Play();
        }
    }

    [ServerRpc]
    private void SubmitInputServerRpc(Vector3 dir, bool wantsSprint)
    {
        // El servidor guarda la dirección y el estado de sprint recibidos del cliente
        if (dir.magnitude > 1f)
        {
            dir.Normalize();
        }

        moveDirection = dir;
        isSprinting = wantsSprint && moveDirection.sqrMagnitude > 0.0001f;
    }

    [ServerRpc]
    private void JumpServerRpc()
    {
        // Guardamos una pequeña ventana de buffer para que el salto se sienta más reactivo
        jumpBufferCounter = jumpBufferTime;

        // Intentamos ejecutar el salto si ya está en el suelo
        TryExecuteJump();
    }

    [ServerRpc]
    private void ReleaseJumpServerRpc()
    {
        // Solo cortamos si de verdad está subiendo
        if (rb == null || rb.linearVelocity.y <= 0f)
        {
            return;
        }

        // Mitad de velocidad vertical: pulsación corta = salto bajo
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f, rb.linearVelocity.z);
    }

    // Comprueba de forma más estable si el jugador está tocando el suelo
    private bool IsGrounded()
    {
        // Evitamos detectar suelo justo en el instante de subir del salto
        if (rb != null && rb.linearVelocity.y > 0.2f)
        {
            return false;
        }

        Vector3 origin = transform.position + Vector3.up * 0.25f;
        return Physics.SphereCast(origin, groundCheckRadius, Vector3.down, out RaycastHit hit, groundCheckDistance, ~0, QueryTriggerInteraction.Ignore)
            && hit.normal.y > 0.5f;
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
        // Solo el jugador que salta escucha el sonido de salto
        if (!IsOwner)
        {
            return;
        }

        if (jumpSound != null)
        {
            if (sonidoSaltar != null)
            {
                jumpSound.PlayOneShot(sonidoSaltar);
            }
            else
            {
                jumpSound.Play();
            }
        }
    }

    public void ApplyKnockback(Vector3 direction, float force, float upwardForce = 0f)
    {
        if (!IsServer || rb == null)
        {
            return;
        }

        Vector3 flat = new Vector3(direction.x, 0f, direction.z);

        if (flat.sqrMagnitude > 0.0001f && force > 0f)
        {
            force = Mathf.Min(force, maxKnockbackSpeed);
            rb.AddForce(flat.normalized * force, ForceMode.Impulse);
        }

        if (upwardForce > 0f)
        {
            upwardForce = Mathf.Min(upwardForce, maxKnockbackSpeed);
            rb.AddForce(Vector3.up * upwardForce, ForceMode.Impulse);
        }

        knockbackTimer = Mathf.Max(knockbackTimer, knockbackDuration);
    }

    public void AddPlatformVelocity(Vector3 velocity)
    {
        if (!IsServer)
        {
            return;
        }

        platformVelocity += new Vector3(velocity.x, 0f, velocity.z);
    }

    public void ResetExternalVelocity()
    {
        externalVelocity = Vector3.zero;
        platformVelocity = Vector3.zero;
        knockbackTimer = 0f;
    }

    private void FixedUpdate()
    {
        // Solo el servidor aplica la física autoritativa
        if (!IsServer || rb == null)
        {
            return;
        }

        if (superSpeedBonus > 0f && SceneManager.GetActiveScene().name != "FallCarrera")
        {
            if (superSpeedRoutine != null)
            {
                StopCoroutine(superSpeedRoutine);
                superSpeedRoutine = null;
            }

            superSpeedBonus = 0f;
        }

        // Actualizamos el buffer de salto y comprobamos si ahora sí toca el suelo
        if (jumpBufferCounter > 0f)
        {
            jumpBufferCounter -= Time.fixedDeltaTime;
            TryExecuteJump();
        }

        float currentSpeed = speed + (isSprinting ? sprintBonus : 0f) + superSpeedBonus;

        float control = knockbackTimer > 0f ? knockbackControl : 1f;
        Vector3 inputVelocity = moveDirection * currentSpeed * control;
        Vector3 external = externalVelocity + platformVelocity;

        Vector3 horizontal = new Vector3(
            inputVelocity.x + external.x,
            0f,
            inputVelocity.z + external.z);

        horizontal = Vector3.ClampMagnitude(horizontal, currentSpeed + maxKnockbackSpeed);

        // Mantenemos la velocidad vertical y aplicamos X y Z
        rb.linearVelocity = new Vector3(horizontal.x, rb.linearVelocity.y, horizontal.z);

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

        externalVelocity = Vector3.MoveTowards(externalVelocity, Vector3.zero, knockbackDamping * Time.fixedDeltaTime);

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
        }

        platformVelocity = Vector3.zero;

        // Actualizamos las variables de animación en el servidor para todos los clientes
        bool moving = moveDirection.sqrMagnitude > 0.0001f;
        bool running = isSprinting || superSpeedBonus > 0f;
        animSpeed.Value = moving ? (running ? 1f : 0.5f) : 0f;
        animGrounded.Value = IsGrounded();
    }
    public void RefreshAnimator()
    {
        animator = GetComponentInChildren<Animator>();
    }
}
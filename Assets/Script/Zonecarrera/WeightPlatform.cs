using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class WeightPlatform : NetworkBehaviour
{
    public enum MoveAxis { X_AdelanteAtras, Z_IzquierdaDerecha, Y_Horizontal }

    public MoveAxis axis = MoveAxis.X_AdelanteAtras;
    public float maxTiltAngle = 20f;
    public float tiltSpeed = 2f;
    public float returnSpeed = 1.5f;
    public bool invert = false;

    public bool useManualTilt = false;
    public float manualTiltAngle = 0f;
    public float currentAngle = 0f;

    public Transform platformPivot;

    private readonly List<Rigidbody> playersOnPlatform = new List<Rigidbody>();
    private readonly HashSet<Collider> platformColliderSet = new HashSet<Collider>();
    private Collider[] platformColliders;
    private Rigidbody rb;
    private Quaternion initialRot;

    private void Awake()
    {
        // Guardamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();

        // Comprobamos si tiene un pivote asignado
        if (platformPivot == null) platformPivot = transform;

        // Guardamos los colliders de la plataforma y sus hijos
        platformColliders = GetComponentsInChildren<Collider>();
        platformColliderSet.Clear();

        foreach (Collider col in platformColliders)
        {
            // Comprobamos que el collider exista y no sea un trigger
            if (col != null && !col.isTrigger)
                platformColliderSet.Add(col);
        }

        // Guardamos la rotación inicial
        initialRot = platformPivot.rotation;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos el ángulo y la lista de jugadores
        currentAngle = 0f;
        playersOnPlatform.Clear();

        // Indicamos que la plataforma no use gravedad
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Guardamos la rotación inicial
        if (platformPivot != null)
            initialRot = platformPivot.rotation;
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor y tenemos los componentes necesarios
        if (!IsServer || rb == null || platformPivot == null) return;

        // Comprobamos qué jugadores están encima de la plataforma
        RefreshPlayersOnPlatform();

        // Indicamos el ángulo al que debe inclinarse
        float target = useManualTilt ? manualTiltAngle : GetTargetAngle();

        // Indicamos la velocidad de inclinación
        float speed = playersOnPlatform.Count > 0 ? tiltSpeed : returnSpeed;

        // Calculamos el movimiento del ángulo
        float maxStep = maxTiltAngle * Mathf.Max(speed, 0.01f) * 0.25f * Time.fixedDeltaTime;
        currentAngle = Mathf.MoveTowards(currentAngle, target, maxStep);

        // Calculamos la rotación final de la plataforma
        Quaternion desiredRot = initialRot * GetAxisRotation(currentAngle);

        // Calculamos el cambio de rotación
        Quaternion deltaRot = desiredRot * Quaternion.Inverse(platformPivot.rotation);
        Vector3 pivotPos = platformPivot.position;

        // Movemos y rotamos la plataforma
        rb.MoveRotation(deltaRot * rb.rotation);
        rb.MovePosition(pivotPos + deltaRot * (rb.position - pivotPos));

        // Movemos a los jugadores que están encima
        foreach (Rigidbody playerRb in playersOnPlatform)
        {
            // Comprobamos si el jugador puede moverse
            if (playerRb == null || playerRb.isKinematic) continue;

            // Comprobamos si el jugador está saltando
            if (playerRb.linearVelocity.y > 0.2f) continue;

            // Calculamos la nueva posición del jugador
            Vector3 nextPos = pivotPos + deltaRot * (playerRb.position - pivotPos);

            // Mantenemos la altura del jugador
            nextPos.y = playerRb.position.y;

            // Movemos al jugador
            playerRb.MovePosition(nextPos);
        }
    }

    private void RefreshPlayersOnPlatform()
    {
        // Reiniciamos la lista de jugadores
        playersOnPlatform.Clear();

        // Comprobamos si hay colliders de plataforma
        if (platformColliderSet.Count == 0) return;

        // Guardamos los jugadores encontrados
        List<PlayerController> players = new List<PlayerController>();

        // Buscamos los jugadores conectados al servidor
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                // Guardamos el objeto del jugador
                NetworkObject obj = client.PlayerObject;
                if (obj == null) continue;

                // Buscamos el controlador del jugador
                PlayerController player = obj.GetComponentInChildren<PlayerController>();
                if (player != null) players.Add(player);
            }
        }

        // Buscamos jugadores de la escena si no hay clientes conectados
        if (players.Count == 0)
            players.AddRange(FindObjectsByType<PlayerController>(FindObjectsSortMode.None));

        // Comprobamos qué jugadores están encima de la plataforma
        foreach (PlayerController player in players)
        {
            // Comprobamos si el jugador existe
            if (player == null) continue;

            // Guardamos el Rigidbody y el collider del jugador
            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            Collider playerCol = player.GetComponentInChildren<Collider>();

            // Comprobamos si tiene los componentes necesarios
            if (playerRb == null || playerCol == null) continue;

            // Comprobamos si el jugador está pisando la plataforma
            if (IsRaycastOnPlatform(playerRb, playerCol))
                playersOnPlatform.Add(playerRb);
        }
    }

    private bool IsRaycastOnPlatform(Rigidbody playerRb, Collider playerCol)
    {
        // Comprobamos si el jugador está saltando
        if (playerRb.linearVelocity.y > 0.2f) return false;

        // Guardamos la posición inferior del jugador
        Bounds pBounds = playerCol.bounds;
        Vector3 rayOrigin = new Vector3(pBounds.center.x, pBounds.min.y + 0.1f, pBounds.center.z);
        float rayDistance = 0.35f;

        // Lanzamos un raycast hacia abajo para comprobar el suelo
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            // Comprobamos si ha tocado la plataforma
            return platformColliderSet.Contains(hit.collider);
        }

        // Indicamos que no está pisando la plataforma
        return false;
    }

    private float GetTargetAngle()
    {
        // Comprobamos si no hay jugadores encima
        if (playersOnPlatform.Count == 0) return 0f;

        // Calculamos la posición media de los jugadores
        float sum = 0f;

        foreach (Rigidbody playerRb in playersOnPlatform)
        {
            // Guardamos la posición del jugador respecto al pivote
            Vector3 offset = playerRb.position - platformPivot.position;

            // Sumamos la posición según el eje de inclinación
            sum += (axis == MoveAxis.X_AdelanteAtras) ? offset.z : offset.x;
        }

        // Calculamos el promedio de posición
        float average = sum / playersOnPlatform.Count;

        // Calculamos el tamaño de la plataforma en el eje elegido
        float halfSize = 0.01f;

        foreach (Collider col in platformColliders)
        {
            // Comprobamos si el collider existe
            if (col == null) continue;

            // Guardamos la mitad del tamaño de la plataforma
            halfSize = Mathf.Max(halfSize, axis == MoveAxis.X_AdelanteAtras ? col.bounds.extents.z : col.bounds.extents.x);
        }

        // Limitamos el peso de los jugadores
        float factor = Mathf.Clamp(average / (halfSize * 0.85f), -1f, 1f);

        // Indicamos el ángulo final según el peso
        return (invert ? -1f : 1f) * factor * maxTiltAngle;
    }

    private Quaternion GetAxisRotation(float angle)
    {
        // Comprobamos si debe inclinarse hacia los lados
        if (axis == MoveAxis.Z_IzquierdaDerecha) return Quaternion.Euler(0f, 0f, angle);

        // Comprobamos si debe girar horizontalmente
        if (axis == MoveAxis.Y_Horizontal) return Quaternion.Euler(0f, angle, 0f);

        // Indicamos la rotación hacia delante y atrás
        return Quaternion.Euler(angle, 0f, 0f);
    }
}
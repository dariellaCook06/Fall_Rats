using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class WeightPlatform : NetworkBehaviour
{
    public float maxTiltAngle = 20f;
    public float tiltSpeed = 2f;
    public float returnSpeed = 1.5f;
    public bool invert = false;

    public Transform platformPivot;

    public AudioClip sonidoPlataforma;

    private readonly List<Rigidbody> playersOnPlatform = new List<Rigidbody>();
    private readonly HashSet<Collider> platformColliderSet = new HashSet<Collider>();
    private Rigidbody rb;
    private Quaternion initialRot;
    private Vector3 pivotLocalPos;
    private AudioSource audioSource;
    private bool isMovingSoundPlaying = false;

    private void Awake()
    {
        // Buscamos el Rigidbody de la plataforma
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();

        // Guardamos los colliders de la plataforma
        Collider[] platformColliders = GetComponentsInChildren<Collider>();

        foreach (Collider col in platformColliders)
        {
            // Comprobamos que no sea un trigger
            if (col != null && !col.isTrigger)
                platformColliderSet.Add(col);
        }

        // Guardamos el punto de giro y la rotación inicial
        CalcularPivote();
        initialRot = transform.rotation;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos la lista de jugadores
        playersOnPlatform.Clear();

        // Configuramos el Rigidbody para mover la plataforma manualmente
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Guardamos el punto de giro y la rotación inicial
        CalcularPivote();
        initialRot = transform.rotation;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        // Comprobamos que solo el servidor mueva la plataforma en red
        bool haySesionDeRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (haySesionDeRed && IsSpawned && !IsServer) return;

        // Buscamos los jugadores que están encima
        RefreshPlayersOnPlatform();

        // Calculamos la inclinación según la posición de los jugadores
        float target = GetTargetAngle();
        float speed = playersOnPlatform.Count > 0 ? tiltSpeed : returnSpeed;

        // Movemos el ángulo suavemente hasta alcanzar el deseado
        float previousAngle = currentAngle;
        currentAngle = Mathf.MoveTowards(currentAngle, target, maxTiltAngle * Mathf.Max(speed, 0.01f) * 0.25f * Time.fixedDeltaTime);

        bool movingNow = Mathf.Abs(currentAngle - previousAngle) > 0.001f;
        if (movingNow != isMovingSoundPlaying)
        {
            isMovingSoundPlaying = movingNow;
            if (haySesionDeRed && IsSpawned)
            {
                SetPlatformSoundClientRpc(movingNow);
            }
            else
            {
                ApplyPlatformSound(movingNow);
            }
        }

        // Calculamos la nueva rotación de la plataforma
        Vector3 worldAxis = (initialRot * Vector3.forward).normalized;
        Quaternion desiredRot = Quaternion.AngleAxis(currentAngle, worldAxis) * initialRot;

        Quaternion deltaRot = desiredRot * Quaternion.Inverse(rb.rotation);
        Vector3 pivotPos = GetPivotWorldPosition();

        // Movemos la plataforma desde su punto de giro
        rb.MoveRotation(desiredRot);
        rb.MovePosition(pivotPos + deltaRot * (rb.position - pivotPos));

        // Movemos también a los jugadores que están encima
        foreach (Rigidbody playerRb in playersOnPlatform)
        {
            if (playerRb == null || playerRb.isKinematic) continue;
            if (playerRb.linearVelocity.y > 0.2f) continue;

            Vector3 nextPos = pivotPos + deltaRot * (playerRb.position - pivotPos);
            nextPos.y = playerRb.position.y;

            playerRb.MovePosition(nextPos);
        }
    }

    [ClientRpc]
    private void SetPlatformSoundClientRpc(bool play)
    {
        ApplyPlatformSound(play);
    }

    private void ApplyPlatformSound(bool play)
    {
        if (audioSource == null || sonidoPlataforma == null) return;

        if (play)
        {
            if (!audioSource.isPlaying || audioSource.clip != sonidoPlataforma)
            {
                audioSource.clip = sonidoPlataforma;
                audioSource.loop = true;
                audioSource.Play();
            }
        }
        else
        {
            if (audioSource.isPlaying && audioSource.clip == sonidoPlataforma)
            {
                audioSource.Stop();
            }
        }
    }

    private float currentAngle = 0f;

    private void CalcularPivote()
    {
        // Buscamos el punto de giro de la plataforma
        Vector3 worldPivot = platformPivot != null ? platformPivot.position : CalcularBounds().center;
        pivotLocalPos = transform.InverseTransformPoint(worldPivot);
    }

    private Bounds CalcularBounds()
    {
        // Calculamos el tamaño de los colliders de la plataforma
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool hayColliders = false;

        foreach (Collider col in platformColliderSet)
        {
            if (col == null) continue;

            // Guardamos el primer collider y unimos los siguientes
            if (!hayColliders)
            {
                bounds = col.bounds;
                hayColliders = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        return bounds;
    }

    private Vector3 GetPivotWorldPosition()
    {
        // Obtenemos la posición actual del punto de giro
        return transform.TransformPoint(pivotLocalPos);
    }

    private void RefreshPlayersOnPlatform()
    {
        // Vaciamos la lista antes de buscar los jugadores
        playersOnPlatform.Clear();

        // Buscamos los jugadores de la partida
        List<PlayerController> players = new List<PlayerController>();

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                NetworkObject obj = client.PlayerObject;
                if (obj == null) continue;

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
            if (player == null) continue;

            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            Collider playerCol = player.GetComponentInChildren<Collider>();

            if (playerRb == null || playerCol == null) continue;

            // Añadimos al jugador si está pisando la plataforma
            if (IsRaycastOnPlatform(playerRb, playerCol))
                playersOnPlatform.Add(playerRb);
        }
    }

    private bool IsRaycastOnPlatform(Rigidbody playerRb, Collider playerCol)
    {
        // No contamos al jugador si está saltando
        if (playerRb.linearVelocity.y > 0.2f) return false;

        // Calculamos el punto desde donde lanzaremos el raycast
        Bounds pBounds = playerCol.bounds;
        Vector3 rayOrigin = new Vector3(pBounds.center.x, pBounds.min.y + 0.1f, pBounds.center.z);

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 0.35f, ~0, QueryTriggerInteraction.Ignore))
        {
            // Comprobamos si el raycast ha tocado la plataforma
            return platformColliderSet.Contains(hit.collider);
        }

        return false;
    }

    private float GetTargetAngle()
    {
        // Si no hay jugadores, la plataforma vuelve a su posición inicial
        if (playersOnPlatform.Count == 0) return 0f;

        Vector3 pivotPos = GetPivotWorldPosition();

        // Calculamos la dirección hacia la que se inclina la plataforma
        Vector3 worldAxis = (initialRot * Vector3.forward).normalized;
        Vector3 downDirection = Vector3.Cross(worldAxis, Vector3.up).normalized;

        float sum = 0f;

        foreach (Rigidbody playerRb in playersOnPlatform)
        {
            // Calculamos la posición del jugador respecto al punto de giro
            Vector3 offset = playerRb.position - pivotPos;
            offset.y = 0f;
            sum += Vector3.Dot(offset, downDirection);
        }

        // Calculamos la posición media de los jugadores
        float average = sum / playersOnPlatform.Count;
        float halfSize = GetHalfSizeAlong(downDirection);
        float factor = Mathf.Clamp(average / (halfSize * 0.85f), -1f, 1f);

        // Devolvemos el ángulo de inclinación
        return (invert ? -1f : 1f) * factor * maxTiltAngle;
    }

    private float GetHalfSizeAlong(Vector3 direction)
    {
        // Comprobamos que la plataforma tenga colliders
        if (platformColliderSet.Count == 0) return 0.01f;

        Bounds bounds = CalcularBounds();

        // Calculamos la mitad del tamaño de la plataforma según la dirección
        float halfSize = Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.y) * bounds.extents.y + Mathf.Abs(direction.z) * bounds.extents.z;

        return Mathf.Max(0.01f, halfSize);
    }
}
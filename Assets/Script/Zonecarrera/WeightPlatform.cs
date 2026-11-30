using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class WeightPlatform : NetworkBehaviour
{
    public enum MoveAxis
    {
        X_AdelanteAtras,
        Z_IzquierdaDerecha,
        Y_Horizontal
    }

    [Header("Configuración")]
    public MoveAxis axis = MoveAxis.X_AdelanteAtras;
    public float maxTiltAngle = 20f;
    public float tiltSpeed = 4f;
    public float returnSpeed = 2.5f;
    public bool invert = false;

    [Tooltip("Centro de giro y referencia de la plataforma")]
    public Transform platformPivot;

    private readonly List<PlayerController> playersOnPlatform = new List<PlayerController>();

    private Rigidbody rb;
    private Quaternion initialPivotRotation;
    private float currentAngle = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (platformPivot == null)
        {
            Collider childCollider = GetComponentInChildren<Collider>();
            if (childCollider != null)
            {
                platformPivot = childCollider.transform;
            }
        }

        if (platformPivot != null)
        {
            initialPivotRotation = platformPivot.rotation;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        currentAngle = 0f;
        playersOnPlatform.Clear();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (platformPivot != null)
        {
            initialPivotRotation = platformPivot.rotation;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        playersOnPlatform.Clear();
        currentAngle = 0f;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;
        if (rb == null || platformPivot == null) return;

        FindPlayersOnPlatform();

        float targetAngle = GetTargetAngle();
        float speed = playersOnPlatform.Count > 0 ? tiltSpeed : returnSpeed;
        currentAngle = Mathf.Lerp(currentAngle, targetAngle, speed * Time.fixedDeltaTime);

        Quaternion desiredRotation = initialPivotRotation * GetAxisRotation(currentAngle);
        Quaternion deltaRotation = desiredRotation * Quaternion.Inverse(platformPivot.rotation);
        Vector3 pivotPos = platformPivot.position;

        rb.MoveRotation(deltaRotation * rb.rotation);
        rb.MovePosition(pivotPos + deltaRotation * (rb.position - pivotPos));

        foreach (PlayerController player in playersOnPlatform)
        {
            if (player == null) continue;

            Rigidbody playerRb = player.GetComponent<Rigidbody>();
            if (playerRb == null || playerRb.isKinematic) continue;

            Vector3 newPlayerPos = pivotPos + deltaRotation * (playerRb.position - pivotPos);

            if (axis == MoveAxis.Y_Horizontal)
            {
                newPlayerPos.y = playerRb.position.y;
            }

            playerRb.MovePosition(newPlayerPos);
        }
    }

    private void FindPlayersOnPlatform()
    {
        playersOnPlatform.Clear();

        if (NetworkManager.Singleton == null) return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject playerObj = client.PlayerObject;
            if (playerObj == null) continue;

            PlayerController player = playerObj.GetComponentInChildren<PlayerController>();
            if (player == null) continue;

            Vector3 localPos = platformPivot.InverseTransformPoint(player.transform.position);

            bool insideXZ = Mathf.Abs(localPos.x) <= 0.65f && Mathf.Abs(localPos.z) <= 0.65f;
            bool abovePlatform = localPos.y > 0.3f && localPos.y < 4f;

            if (insideXZ && abovePlatform)
            {
                playersOnPlatform.Add(player);
            }
        }
    }

    private float GetTargetAngle()
    {
        if (playersOnPlatform.Count == 0) return 0f;

        float sum = 0f;

        foreach (PlayerController player in playersOnPlatform)
        {
            Vector3 localPos = platformPivot.InverseTransformPoint(player.transform.position);

            if (axis == MoveAxis.X_AdelanteAtras)
            {
                sum += localPos.z;
            }
            else if (axis == MoveAxis.Z_IzquierdaDerecha)
            {
                sum += localPos.x;
            }
            else
            {
                sum += localPos.x;
            }
        }

        float average = sum / playersOnPlatform.Count;
        float weightFactor = Mathf.Clamp(average / 0.5f, -1f, 1f);
        float direction = invert ? -1f : 1f;

        return direction * weightFactor * maxTiltAngle;
    }

    private Quaternion GetAxisRotation(float angle)
    {
        if (axis == MoveAxis.Z_IzquierdaDerecha)
        {
            return Quaternion.Euler(0f, 0f, angle);
        }

        if (axis == MoveAxis.Y_Horizontal)
        {
            return Quaternion.Euler(0f, angle, 0f);
        }

        return Quaternion.Euler(angle, 0f, 0f);
    }
}
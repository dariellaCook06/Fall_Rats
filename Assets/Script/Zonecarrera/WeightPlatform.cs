using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class WeightPlatform : NetworkBehaviour
{
    [Header("Configuración de inclinación")]
    [SerializeField] private float maxTiltAngle = 20f;
    [SerializeField] private float tiltSpeed = 4f;
    [SerializeField] private float returnSpeed = 2.5f;

    private readonly List<Transform> playersOnPlatform = new List<Transform>();

    private Quaternion initialRotation;

    private void Awake()
    {
        // Guardamos la rotación inicial
        initialRotation = transform.localRotation;
    }

    private void FixedUpdate()
    {
        // Comprobamos si somos el servidor
        if (!IsServer) return;

        // Calculamos la rotación final
        Quaternion targetRotation = CalculateTargetRotation();

        // Indicamos la velocidad de inclinación
        float speed = playersOnPlatform.Count > 0 ? tiltSpeed : returnSpeed;

        // Inclinamos la plataforma
        transform.localRotation = Quaternion.Lerp(
            transform.localRotation,
            targetRotation,
            speed * Time.fixedDeltaTime
        );
    }

    private Quaternion CalculateTargetRotation()
    {
        // Comprobamos si no hay jugadores
        if (playersOnPlatform.Count == 0)
        {
            // Indicamos la rotación inicial
            return initialRotation;
        }

        // Calculamos la posición media de los jugadores
        float averageLocalX = 0f;

        foreach (Transform player in playersOnPlatform)
        {
            if (player != null)
            {
                // Guardamos la posición del jugador
                Vector3 localPos = transform.InverseTransformPoint(player.position);
                averageLocalX += localPos.x;
            }
        }

        // Calculamos el promedio
        averageLocalX /= playersOnPlatform.Count;

        // Limitamos el peso de los jugadores
        float weightFactor = Mathf.Clamp(averageLocalX / 3f, -1f, 1f);

        // Calculamos la inclinación
        float targetZ = -weightFactor * maxTiltAngle;

        // Indicamos la rotación final
        return initialRotation * Quaternion.Euler(0f, 0f, targetZ);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Comprobamos si somos el servidor
        if (!IsServer) return;

        // Comprobamos si es un jugador
        if (collision.gameObject.TryGetComponent<NetworkObject>(out _))
        {
            // Comprobamos si no está guardado
            if (!playersOnPlatform.Contains(collision.transform))
            {
                // Guardamos al jugador
                playersOnPlatform.Add(collision.transform);
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Comprobamos si somos el servidor
        if (!IsServer) return;

        // Quitamos al jugador de la lista
        playersOnPlatform.Remove(collision.transform);
    }
}

using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class RodilloBajada : NetworkBehaviour
{
    [Header("Referencias del rodillo")]
    public GameObject cylinderObject;
    public Transform startPoint;
    public Transform endPoint;

    [Header("Movimiento y tiempos")]
    public float moveSpeed = 6f;
    public float rollSpeed = 360f;
    public float respawnDelay = 2f;

    private Rigidbody rb;
    private bool isMoving = false;
    private bool isWaiting = false;

    private void Awake()
    {
        if (cylinderObject == null) return;

        // Configuramos el Rigidbody para mover el rodillo
        rb = cylinderObject.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Comprobamos que estemos en el servidor
        if (!IsServer) return;

        // Iniciamos el movimiento del rodillo
        StartRoller();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Limpiamos las corrutinas y los estados del rodillo
        StopAllCoroutines();
        isMoving = false;
        isWaiting = false;
    }

    private void StartRoller()
    {
        if (!IsServer || cylinderObject == null || startPoint == null || endPoint == null) return;

        // Colocamos el rodillo en el punto inicial
        cylinderObject.transform.position = startPoint.position;
        if (rb != null)
        {
            rb.position = startPoint.position;
        }

        // Indicamos que el rodillo puede moverse
        isWaiting = false;
        isMoving = true;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !isMoving || isWaiting || cylinderObject == null || endPoint == null) return;

        Vector3 currentPos = rb != null ? rb.position : cylinderObject.transform.position;
        Vector3 newPos = Vector3.MoveTowards(currentPos, endPoint.position, moveSpeed * Time.fixedDeltaTime);

        // Movemos el rodillo hacia el punto final
        if (rb != null)
        {
            rb.MovePosition(newPos);
        }
        else
        {
            cylinderObject.transform.position = newPos;
        }

        // Calculamos la dirección del movimiento para hacer girar el rodillo
        Vector3 horizontalMove = endPoint.position - currentPos;
        horizontalMove.y = 0f;

        if (horizontalMove.sqrMagnitude > 0.0001f)
        {
            Vector3 rollAxis = Vector3.Cross(Vector3.up, horizontalMove.normalized);
            Quaternion rollStep = Quaternion.AngleAxis(rollSpeed * Time.fixedDeltaTime, rollAxis);

            if (rb != null)
            {
                rb.MoveRotation(rollStep * rb.rotation);
            }
            else
            {
                cylinderObject.transform.rotation = rollStep * cylinderObject.transform.rotation;
            }
        }

        // Comprobamos si el rodillo ha llegado al final
        if (Vector3.Distance(newPos, endPoint.position) <= 0.05f)
        {
            isMoving = false;

            // Esperamos antes de volver a colocar el rodillo
            StartCoroutine(RespawnAfterDelay());
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        isWaiting = true;

        // Esperamos el tiempo indicado antes de volver al inicio
        yield return new WaitForSeconds(respawnDelay);

        // Volvemos a iniciar el movimiento del rodillo
        StartRoller();
    }
}

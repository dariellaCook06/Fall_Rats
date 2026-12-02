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
        // Comprobamos si tenemos el objeto del rodillo
        if (cylinderObject == null)
        {
            return;
        }

        // Buscamos el Rigidbody del rodillo
        rb = cylinderObject.GetComponent<Rigidbody>();
        ConfigureRigidbody();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Configuramos el Rigidbody e iniciamos el rodillo
        ConfigureRigidbody();
        StartRoller();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas y el movimiento
        StopAllCoroutines();
        isMoving = false;
        isWaiting = false;
    }

    private void ConfigureRigidbody()
    {
        // Comprobamos si tenemos un Rigidbody
        if (rb == null)
        {
            return;
        }

        // Configuramos el Rigidbody para moverlo manualmente
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void StartRoller()
    {
        // Comprobamos si podemos iniciar el rodillo
        if (!IsServer || cylinderObject == null || startPoint == null || endPoint == null)
        {
            return;
        }

        // Colocamos el rodillo en el punto inicial
        SetRollerPosition(startPoint.position);
        isWaiting = false;
        isMoving = true;
    }

    private void FixedUpdate()
    {
        // Comprobamos si el rodillo puede moverse
        if (!IsServer || !isMoving || isWaiting || cylinderObject == null || endPoint == null)
        {
            return;
        }

        // Calculamos la nueva posición y el giro del rodillo
        Vector3 currentPos = rb != null ? rb.position : cylinderObject.transform.position;
        Vector3 newPos = Vector3.MoveTowards(currentPos, endPoint.position, moveSpeed * Time.fixedDeltaTime);
        float rollAngle = rollSpeed * Time.fixedDeltaTime;

        // Direccion horizontal de avance (la altura de la rampa no influye en el eje de giro)
        Vector3 travel = endPoint.position - currentPos;
        travel.y = 0f;

        // Movemos el rodillo
        if (rb != null)
        {
            rb.MovePosition(newPos);
        }
        else
        {
            cylinderObject.transform.position = newPos;
        }

        // Rodamos sobre el eje horizontal perpendicular al avance (up x direccion).
        // Asi el cilindro rueda siempre en el sentido en el que se desplaza,
        // sin depender de como venga orientado el modelo del rodillo.
        if (travel.sqrMagnitude > 0.0001f)
        {
            Vector3 rollAxis = Vector3.Cross(Vector3.up, travel.normalized);
            Quaternion rollStep = Quaternion.AngleAxis(rollAngle, rollAxis);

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
            StartCoroutine(RespawnAfterDelay());
        }
    }

    private void SetRollerPosition(Vector3 targetPos)
    {
        // Colocamos el rodillo en la posición indicada
        if (rb != null)
        {
            rb.position = targetPos;
        }
        else
        {
            cylinderObject.transform.position = targetPos;
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        // Esperamos antes de volver a colocar el rodillo
        isWaiting = true;
        yield return new WaitForSeconds(respawnDelay);

        // Iniciamos de nuevo el movimiento
        StartRoller();
    }
}

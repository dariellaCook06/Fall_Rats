using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(NetworkObject))]
public class NetworkGrabbable : NetworkBehaviour
{
    [Header("Ajustes de agarre y lanzamiento")]
    public Vector3 holdLocalPosition = new Vector3(0f, 0f, 1f);
    public float throwForwardForce = 12f;
    public float throwUpwardForce = 3f;

    public NetworkVariable<bool> isGrabbed = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private Rigidbody rb;
    private NetworkObject netObj;
    private Collider[] grabbableColliders;
    private Collider[] ignoredPlayerColliders;

    private void Awake()
    {
        // Guardamos los componentes del objeto
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();

        // Guardamos los colliders del objeto y sus hijos
        grabbableColliders = GetComponentsInChildren<Collider>(true);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Indicamos cuándo cambia el estado de agarre
        isGrabbed.OnValueChanged += OnGrabbedChanged;

        // Actualizamos el estado del objeto
        ApplyGrabbedState(isGrabbed.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Dejamos de comprobar los cambios de agarre
        isGrabbed.OnValueChanged -= OnGrabbedChanged;

        // Restauramos las colisiones
        SetIgnorePlayerCollisions(null, false);
    }

    private void OnGrabbedChanged(bool previousValue, bool newValue)
    {
        // Actualizamos el estado del objeto
        ApplyGrabbedState(newValue);
    }

    private void ApplyGrabbedState(bool grabbed)
    {
        // Comprobamos si tiene Rigidbody
        if (rb == null) return;

        // Activamos o desactivamos la física
        rb.isKinematic = grabbed;

        if (grabbed)
        {
            // Reiniciamos las velocidades del objeto
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Comprobamos si somos un cliente
            if (!IsServer)
            {
                // Colocamos el objeto en la posición del jugador
                transform.localPosition = holdLocalPosition;
                transform.localRotation = Quaternion.identity;
            }
        }
    }

    public bool TryGrabByServer(NetworkObject playerNetObj)
    {
        // Comprobamos si podemos agarrar el objeto
        if (!IsServer || isGrabbed.Value || playerNetObj == null || netObj == null)
            return false;

        // Transferimos la propiedad al jugador
        netObj.ChangeOwnership(playerNetObj.OwnerClientId);

        // Desactivamos la física antes de agarrarlo
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Comprobamos si podemos unir el objeto al jugador
        if (!netObj.TrySetParent(playerNetObj, false))
        {
            // Restauramos la física si falla
            rb.isKinematic = false;
            netObj.RemoveOwnership();
            return false;
        }

        // Colocamos el objeto en la posición indicada
        transform.localPosition = holdLocalPosition;
        transform.localRotation = Quaternion.identity;

        // Indicamos que el objeto está agarrado
        isGrabbed.Value = true;

        // Evitamos las colisiones con el jugador
        SetIgnorePlayerCollisions(playerNetObj.gameObject, true);

        return true;
    }

    public void ThrowByServer(Vector3 forwardDir)
    {
        // Comprobamos si podemos lanzar el objeto
        if (!IsServer || !isGrabbed.Value || netObj == null)
            return;

        // Quitamos el objeto del jugador
        netObj.TryRemoveParent();
        isGrabbed.Value = false;

        // Activamos la física y reiniciamos las velocidades
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Calculamos la dirección del lanzamiento
        Vector3 dir = forwardDir.sqrMagnitude > 0.001f ? forwardDir.normalized : transform.forward;

        // Aplicamos la fuerza del lanzamiento
        Vector3 impulse = (dir * throwForwardForce) + (Vector3.up * throwUpwardForce);
        rb.AddForce(impulse, ForceMode.Impulse);

        // Restauramos las colisiones y la propiedad del objeto
        SetIgnorePlayerCollisions(null, false);
        netObj.RemoveOwnership();
    }

    private void SetIgnorePlayerCollisions(GameObject playerObj, bool ignore)
    {
        // Guardamos los colliders del jugador
        if (ignore && playerObj != null)
        {
            ignoredPlayerColliders = playerObj.GetComponentsInChildren<Collider>(true);
        }

        // Comprobamos si tenemos colliders guardados
        if (ignoredPlayerColliders == null || grabbableColliders == null)
            return;

        // Recorremos los colliders del objeto
        foreach (Collider myCol in grabbableColliders)
        {
            if (myCol == null) continue;

            // Recorremos los colliders del jugador
            foreach (Collider playerCol in ignoredPlayerColliders)
            {
                if (playerCol == null) continue;

                // Activamos o desactivamos la colisión
                Physics.IgnoreCollision(myCol, playerCol, ignore);
            }
        }

        // Limpiamos la lista de colliders del jugador
        if (!ignore)
        {
            ignoredPlayerColliders = null;
        }
    }
}
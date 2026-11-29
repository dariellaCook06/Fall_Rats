
using Unity.Netcode;
using UnityEngine;

public class NetworkGrabbable : NetworkBehaviour
{
    [Header("AJUSTES AL AGARRAR Y LANZAR")]
    public Vector3 holdLocalPosition = new Vector3(0f, 0f, 1f);
    public float throwForwardForce = 12f;
    public float throwUpwardForce = 3f;

    public NetworkVariable<bool> isGrabbed = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private Rigidbody rb;
    private NetworkObject netObj;
    private Collider[] grabbableColliders;
    private Collider[] ignoredPlayerColliders;

    private void Awake()
    {
        // Buscamos los componentes del objeto
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();
        grabbableColliders = GetComponentsInChildren<Collider>(true);
    }

    public bool TryGrabByServer(NetworkObject playerNetObj)
    {
        // Comprobamos si podemos recoger el objeto
        if (!IsServer || isGrabbed.Value || playerNetObj == null || netObj == null)
        {
            return false;
        }

        // Asignamos el objeto al jugador
        netObj.ChangeOwnership(playerNetObj.OwnerClientId);
        isGrabbed.Value = true;

        // Detenemos el movimiento del objeto
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Colocamos el objeto como hijo del jugador
        if (!netObj.TrySetParent(playerNetObj, false))
        {
            isGrabbed.Value = false;
            rb.isKinematic = false;
            netObj.RemoveOwnership();
            return false;
        }

        // Indicamos la posición y rotación del objeto al recogerlo
        transform.localPosition = holdLocalPosition;
        transform.localRotation = Quaternion.identity;

        // Ignoramos las colisiones entre el objeto y el jugador
        SetIgnorePlayerCollisions(playerNetObj.gameObject, true);
        return true;
    }

    public void ThrowByServer(Vector3 forwardDir)
    {
        // Comprobamos si podemos lanzar el objeto
        if (!IsServer || !isGrabbed.Value || netObj == null)
        {
            return;
        }

        // Soltamos el objeto del jugador
        isGrabbed.Value = false;
        netObj.TryRemoveParent();

        // Activamos la física y reiniciamos su movimiento
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Calculamos la dirección y la fuerza del lanzamiento
        Vector3 dir = forwardDir.sqrMagnitude > 0.001f ? forwardDir.normalized : transform.forward;
        Vector3 impulse = (dir * throwForwardForce) + (Vector3.up * throwUpwardForce);
        rb.AddForce(impulse, ForceMode.Impulse);

        // Activamos de nuevo las colisiones con el jugador
        SetIgnorePlayerCollisions(null, false);
        netObj.RemoveOwnership();
    }

    private void SetIgnorePlayerCollisions(GameObject playerObj, bool ignore)
    {
        // Guardamos los colliders del jugador al recoger el objeto
        if (ignore && playerObj != null)
        {
            ignoredPlayerColliders = playerObj.GetComponentsInChildren<Collider>(true);
        }

        // Comprobamos si tenemos colliders para ignorar
        if (ignoredPlayerColliders == null || grabbableColliders == null)
        {
            return;
        }

        // Recorremos los colliders del objeto
        foreach (Collider eggCol in grabbableColliders)
        {
            if (eggCol == null)
            {
                continue;
            }

            // Recorremos los colliders del jugador
            foreach (Collider playerCol in ignoredPlayerColliders)
            {
                if (playerCol == null)
                {
                    continue;
                }

                // Indicamos si queremos ignorar la colisión
                Physics.IgnoreCollision(eggCol, playerCol, ignore);
            }
        }

        // Limpiamos la lista al volver a activar las colisiones
        if (!ignore)
        {
            ignoredPlayerColliders = null;
        }
    }
}

using Unity.Netcode;
using UnityEngine;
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

    public NetworkVariable<ulong> currentHolderNetId = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private Rigidbody rb;
    private NetworkObject netObj;
    private Collider[] grabbableColliders;
    private Collider[] ignoredPlayerColliders;

    private ulong holderClientId = ulong.MaxValue;

    private void Awake()
    {
        // Guardamos los componentes del objeto
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();

        // Guardamos los colliders del objeto y sus hijos
        grabbableColliders = GetComponentsInChildren<Collider>(true);

        // Si el dueño se desconecta, el objeto no se destruye
        if (netObj != null)
        {
            netObj.DontDestroyWithOwner = true;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Nos suscribimos a los cambios de estado de agarre
        isGrabbed.OnValueChanged += OnGrabbedChanged;

        // El servidor escucha las desconexiones para soltar el objeto
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }

        // Aplicamos el estado inicial al entrar en red
        ApplyGrabbedState(isGrabbed.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Nos desuscribimos para evitar fugas de memoria
        isGrabbed.OnValueChanged -= OnGrabbedChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        // Restauramos las colisiones
        SetIgnorePlayerCollisions(null, false);
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer)
            return;

        // Solo actuamos si el que se ha desconectado era el portador
        if (holderClientId == ulong.MaxValue || holderClientId != clientId)
            return;

        ReleaseByServer();
    }

    private void OnGrabbedChanged(bool previousValue, bool newValue)
    {
        // Aplicamos el estado cuando cambia isGrabbed en red
        ApplyGrabbedState(newValue);
    }

    private void ApplyGrabbedState(bool grabbed)
    {
        if (rb == null) return;

        if (grabbed)
        {
            // Al agarrar: cinemático y sin velocidades en servidor y clientes
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Colocamos el objeto en la posición local indicada
            transform.localPosition = holdLocalPosition;
            transform.localRotation = Quaternion.identity;

            // Evitamos colisiones con el jugador que lo lleva
            GameObject holderObj = GetHolderGameObject();
            if (holderObj != null)
            {
                SetIgnorePlayerCollisions(holderObj, true);
            }
        }
        else
        {
            // Restauramos colisiones al soltar
            SetIgnorePlayerCollisions(null, false);

            // Solo el servidor activa la física dinámica; los clientes quedan cinemáticos
            rb.isKinematic = !IsServer;
        }
    }

    public bool TryGrabByServer(NetworkObject playerNetObj)
    {
        // Solo el servidor valida y ejecuta el agarre
        if (!IsServer || isGrabbed.Value || playerNetObj == null || netObj == null)
            return false;

        // Transferimos la propiedad al jugador
        netObj.ChangeOwnership(playerNetObj.OwnerClientId);
        holderClientId = playerNetObj.OwnerClientId;

        // Desactivamos físicas antes de emparentar
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Emparentamos en red (requiere NetworkObject en el jugador)
        if (!netObj.TrySetParent(playerNetObj, false))
        {
            rb.isKinematic = false;
            holderClientId = ulong.MaxValue;
            netObj.RemoveOwnership();
            return false;
        }

        // Guardamos el ID del portador y marcamos como agarrado
        currentHolderNetId.Value = playerNetObj.NetworkObjectId;
        isGrabbed.Value = true;

        // Colocamos en posición local (0, 0, 1)
        transform.localPosition = holdLocalPosition;
        transform.localRotation = Quaternion.identity;

        return true;
    }

    public void ThrowByServer(Vector3 forwardDir)
    {
        // Solo el servidor valida y ejecuta el lanzamiento
        if (!IsServer || !isGrabbed.Value || netObj == null)
            return;

        // Quitamos el padre en red y actualizamos variables
        netObj.TryRemoveParent();
        currentHolderNetId.Value = ulong.MaxValue;
        holderClientId = ulong.MaxValue;
        isGrabbed.Value = false;

        // Activamos física en servidor y limpiamos velocidades acumuladas
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Calculamos y aplicamos el impulso de lanzamiento
        Vector3 dir = forwardDir.sqrMagnitude > 0.001f ? forwardDir.normalized : transform.forward;
        Vector3 impulse = (dir * throwForwardForce) + (Vector3.up * throwUpwardForce);
        rb.AddForce(impulse, ForceMode.Impulse);

        // Devolvemos la propiedad al servidor
        netObj.RemoveOwnership();
    }

    public void ReleaseByServer()
    {
        // Suelta el objeto sin impulso, por ejemplo si el portador se desconecta
        if (!IsServer || netObj == null)
            return;

        netObj.TryRemoveParent();
        currentHolderNetId.Value = ulong.MaxValue;
        holderClientId = ulong.MaxValue;
        isGrabbed.Value = false;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // La propiedad vuelve al servidor
        netObj.RemoveOwnership();
    }

    private GameObject GetHolderGameObject()
    {
        if (NetworkManager.Singleton == null || currentHolderNetId.Value == ulong.MaxValue)
            return null;

        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(currentHolderNetId.Value, out NetworkObject holder))
        {
            return holder.gameObject;
        }

        return null;
    }

    private void SetIgnorePlayerCollisions(GameObject playerObj, bool ignore)
    {
        if (ignore && playerObj != null)
        {
            ignoredPlayerColliders = playerObj.GetComponentsInChildren<Collider>(true);
        }

        if (ignoredPlayerColliders == null || grabbableColliders == null)
            return;

        foreach (Collider myCol in grabbableColliders)
        {
            if (myCol == null) continue;

            foreach (Collider playerCol in ignoredPlayerColliders)
            {
                if (playerCol == null) continue;
                Physics.IgnoreCollision(myCol, playerCol, ignore);
            }
        }

        if (!ignore)
        {
            ignoredPlayerColliders = null;
        }
    }
}
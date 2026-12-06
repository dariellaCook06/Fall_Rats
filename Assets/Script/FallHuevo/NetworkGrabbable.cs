using Unity.Netcode;
using Unity.Netcode.Components;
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
    private NetworkTransform networkTransform;
    private Collider[] grabbableColliders;
    private Collider[] ignoredPlayerColliders;

    private ulong holderClientId = ulong.MaxValue;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();
        networkTransform = GetComponent<NetworkTransform>();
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

        isGrabbed.OnValueChanged += OnGrabbedChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }

        ApplyGrabbedState(isGrabbed.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        isGrabbed.OnValueChanged -= OnGrabbedChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        SetIgnorePlayerCollisions(null, false);
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer)
            return;

        if (holderClientId == ulong.MaxValue || holderClientId != clientId)
            return;

        ReleaseByServer();
    }

    private void OnGrabbedChanged(bool previousValue, bool newValue)
    {
        ApplyGrabbedState(newValue);
    }

    private void ApplyGrabbedState(bool grabbed)
    {
        if (rb == null) return;

        if (grabbed)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Solo movemos el huevo cuando el parenting ya está aplicado
            if (transform.parent != null)
            {
                transform.localPosition = holdLocalPosition;
                transform.localRotation = Quaternion.identity;
            }

            GameObject holderObj = GetHolderGameObject();
            if (holderObj != null)
            {
                SetIgnorePlayerCollisions(holderObj, true);
            }
        }
        else
        {
            SetIgnorePlayerCollisions(null, false);
            rb.isKinematic = !IsServer;
        }
    }

    public bool TryGrabByServer(NetworkObject playerNetObj)
    {
        if (!IsServer || isGrabbed.Value || playerNetObj == null || netObj == null)
            return false;

        netObj.ChangeOwnership(playerNetObj.OwnerClientId);
        holderClientId = playerNetObj.OwnerClientId;

        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 previousWorldPosition = transform.position;
        Quaternion previousWorldRotation = transform.rotation;

        transform.localPosition = holdLocalPosition;
        transform.localRotation = Quaternion.identity;

        if (!netObj.TrySetParent(playerNetObj, false))
        {
            transform.SetPositionAndRotation(previousWorldPosition, previousWorldRotation);
            rb.isKinematic = false;
            holderClientId = ulong.MaxValue;
            netObj.RemoveOwnership();
            return false;
        }

        currentHolderNetId.Value = playerNetObj.NetworkObjectId;
        isGrabbed.Value = true;

        // Forzamos que los clientes hagan snap sin interpolar desde la posición anterior
        if (networkTransform != null && networkTransform.CanCommitToTransform)
        {
            networkTransform.Teleport(holdLocalPosition, Quaternion.identity, transform.localScale);
        }

        return true;
    }

    public void ThrowByServer(Vector3 forwardDir)
    {
        if (!IsServer || !isGrabbed.Value || netObj == null)
            return;

        netObj.TryRemoveParent();
        currentHolderNetId.Value = ulong.MaxValue;
        holderClientId = ulong.MaxValue;
        isGrabbed.Value = false;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 dir = forwardDir.sqrMagnitude > 0.001f ? forwardDir.normalized : transform.forward;
        Vector3 impulse = (dir * throwForwardForce) + (Vector3.up * throwUpwardForce);
        rb.AddForce(impulse, ForceMode.Impulse);

        netObj.RemoveOwnership();
    }

    public void ReleaseByServer()
    {
        if (!IsServer || netObj == null)
            return;

        netObj.TryRemoveParent();
        currentHolderNetId.Value = ulong.MaxValue;
        holderClientId = ulong.MaxValue;
        isGrabbed.Value = false;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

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
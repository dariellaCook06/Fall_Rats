
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerGrabThrow : NetworkBehaviour
{
    [Header("DETECCIÓN Y LANZAMIENTO")]
    public float pickupRadius = 2.2f;
    public Transform throwOrigin;

    private NetworkObject playerNetObj;
    private NetworkGrabbable currentGrabbable;

    private void Awake()
    {
        // Buscamos el NetworkObject del jugador
        playerNetObj = GetComponent<NetworkObject>();
    }

    private void Update()
    {
        // Comprobamos si somos el jugador local
        if (!IsOwner)
        {
            return;
        }

        // Comprobamos si se ha pulsado la tecla F
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            // Comprobamos si el jugador no tiene ningún objeto
            if (currentGrabbable == null)
            {
                // Buscamos el objeto libre más cercano
                NetworkGrabbable target = FindClosestFreeGrabbable();
                if (target != null)
                {
                    // Solicitamos recoger el objeto
                    RequestGrabServerRpc(target.NetworkObjectId);
                }
            }
            else
            {
                // Guardamos la dirección hacia donde se lanzará el objeto
                Vector3 dir = throwOrigin != null ? throwOrigin.forward : transform.forward;

                // Solicitamos lanzar el objeto
                RequestThrowServerRpc(currentGrabbable.NetworkObjectId, dir);
                currentGrabbable = null;
            }
        }
    }

    private NetworkGrabbable FindClosestFreeGrabbable()
    {
        // Buscamos los objetos que están dentro del radio de recogida
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius);
        NetworkGrabbable best = null;
        float bestDist = float.MaxValue;

        // Recorremos los objetos encontrados
        foreach (Collider hit in hits)
        {
            if (hit == null)
            {
                continue;
            }

            // Buscamos el objeto que se puede recoger
            NetworkGrabbable grabbable = hit.GetComponentInParent<NetworkGrabbable>();
            if (grabbable == null || grabbable.isGrabbed.Value)
            {
                continue;
            }

            // Calculamos la distancia hasta el objeto
            float dist = Vector3.Distance(transform.position, grabbable.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = grabbable;
            }
        }

        // Devolvemos el objeto más cercano
        return best;
    }

    private bool TryGetGrabbable(ulong grabbableNetId, out NetworkGrabbable grabbable)
    {
        // Inicializamos el objeto
        grabbable = null;

        // Buscamos el objeto en los objetos de red
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(grabbableNetId, out NetworkObject targetNetObj))
        {
            return false;
        }

        // Buscamos el componente del objeto
        grabbable = targetNetObj.GetComponent<NetworkGrabbable>();
        return grabbable != null;
    }

    [ServerRpc]
    private void RequestGrabServerRpc(ulong grabbableNetId)
    {
        // Comprobamos si el objeto existe y está libre
        if (!TryGetGrabbable(grabbableNetId, out NetworkGrabbable grabbable) || grabbable.isGrabbed.Value)
        {
            return;
        }

        // Comprobamos la distancia entre el jugador y el objeto
        float dist = Vector3.Distance(transform.position, grabbable.transform.position);
        if (dist > pickupRadius + 1.5f)
        {
            return;
        }

        // Comprobamos si se ha podido recoger el objeto
        if (grabbable.TryGrabByServer(playerNetObj))
        {
            // Confirmamos que el jugador ha recogido el objeto
            ConfirmGrabClientRpc(grabbableNetId);
        }
    }

    [ClientRpc]
    private void ConfirmGrabClientRpc(ulong grabbableNetId)
    {
        // Comprobamos si somos el jugador local
        if (!IsOwner)
        {
            return;
        }

        // Guardamos el objeto que hemos recogido
        if (TryGetGrabbable(grabbableNetId, out NetworkGrabbable grabbable))
        {
            currentGrabbable = grabbable;
        }
    }

    [ServerRpc]
    private void RequestThrowServerRpc(ulong grabbableNetId, Vector3 forwardDir)
    {
        // Comprobamos si el objeto existe y está recogido
        if (!TryGetGrabbable(grabbableNetId, out NetworkGrabbable grabbable) || !grabbable.isGrabbed.Value)
        {
            return;
        }

        // Comprobamos si el objeto pertenece al jugador
        if (grabbable.NetworkObject.OwnerClientId != OwnerClientId)
        {
            return;
        }

        // Lanzamos el objeto desde el servidor
        grabbable.ThrowByServer(forwardDir);
    }
}

using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerGrabThrow : NetworkBehaviour
{
    [Header("DETECCIÓN Y LANZAMIENTO")]
    public float pickupRadius = 2.2f;
    public Transform throwOrigin;

    public AudioClip sonidoAgarrar;
    public AudioClip sonidoSoltar;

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
                // El cliente solo solicita agarrar; el servidor busca el huevo
                RequestGrabServerRpc();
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

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        if (!IsServer)
            return;

        // Si el jugador desaparece en el servidor, soltamos lo que lleve
        ReleaseHeldGrabbablesOnServer();
    }

    private void ReleaseHeldGrabbablesOnServer()
    {
        if (NetworkManager.Singleton == null || playerNetObj == null)
            return;

        bool releasedAny = false;

        foreach (NetworkObject obj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            if (obj == null)
                continue;

            NetworkGrabbable grabbable = obj.GetComponent<NetworkGrabbable>();
            if (grabbable == null)
                continue;

            if (grabbable.currentHolderNetId.Value != playerNetObj.NetworkObjectId)
                continue;

            grabbable.ReleaseByServer();
            releasedAny = true;
        }

        if (releasedAny)
        {
            PlayReleaseSoundClientRpc();
        }
    }

    private NetworkGrabbable FindClosestFreeGrabbableServer()
    {
        // La detección física se hace en el servidor
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius);
        NetworkGrabbable best = null;
        float bestDist = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            NetworkGrabbable grabbable = hit.GetComponentInParent<NetworkGrabbable>();
            if (grabbable == null || grabbable.isGrabbed.Value)
                continue;

            if (grabbable.NetworkObject == null || !grabbable.NetworkObject.IsSpawned)
                continue;

            float dist = Vector3.Distance(transform.position, grabbable.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = grabbable;
            }
        }

        return best;
    }

    private bool IsPlayerHoldingGrabbableServer()
    {
        if (NetworkManager.Singleton == null || playerNetObj == null)
            return false;

        foreach (NetworkObject obj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            if (obj == null)
                continue;

            NetworkGrabbable grabbable = obj.GetComponent<NetworkGrabbable>();
            if (grabbable == null)
                continue;

            if (grabbable.currentHolderNetId.Value == playerNetObj.NetworkObjectId)
                return true;
        }

        return false;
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
    private void RequestGrabServerRpc()
    {
        if (playerNetObj == null || IsPlayerHoldingGrabbableServer())
            return;

        // El servidor elige el huevo libre más cercano
        NetworkGrabbable grabbable = FindClosestFreeGrabbableServer();
        if (grabbable == null)
            return;

        // Comprobamos si se ha podido recoger el objeto
        if (grabbable.TryGrabByServer(playerNetObj))
        {
            PlayGrabSoundClientRpc();

            // Confirmamos que el jugador ha recogido el objeto
            ConfirmGrabClientRpc(grabbable.NetworkObjectId);
        }
    }

    [ClientRpc]
    private void PlayGrabSoundClientRpc()
    {
        // Solo el jugador dueño escucha cuando agarra un huevo
        if (!IsOwner)
        {
            return;
        }

        if (sonidoAgarrar != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoAgarrar);
            }
        }
    }

    [ClientRpc]
    private void PlayReleaseSoundClientRpc()
    {
        // Solo el jugador dueño escucha cuando lanza o suelta un huevo
        if (!IsOwner)
        {
            return;
        }

        if (sonidoSoltar != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoSoltar);
            }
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
        PlayReleaseSoundClientRpc();
    }
}
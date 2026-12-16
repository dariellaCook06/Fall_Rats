using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ZonaCambioPersonaje : MonoBehaviour
{
    public GameObject promptCanvas;
    public GameObject changePlayerCanvas;

    private bool puedeInteractuar;
    private bool menuAbierto;

    private void Start()
    {
        if (promptCanvas != null)
        {
            promptCanvas.SetActive(false);
        }

        if (changePlayerCanvas != null)
        {
            changePlayerCanvas.SetActive(false);
        }
    }

    private void Update()
    {
        if (!puedeInteractuar || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.uKey.wasPressedThisFrame)
        {
            if (menuAbierto)
            {
                CerrarMenu();
            }
            else
            {
                AbrirMenu();
            }
        }
    }

    private void LateUpdate()
    {
        if (promptCanvas != null && promptCanvas.activeSelf && PlayerCamera.LocalTarget != null)
        {
            Vector3 objetivo = PlayerCamera.LocalTarget.position + Vector3.up * 1.5f;
            promptCanvas.transform.LookAt(2f * promptCanvas.transform.position - objetivo);
        }
    }

    private void AbrirMenu()
    {
        menuAbierto = true;
        PlayerCamera.SetCursorVisible(true);

        if (promptCanvas != null)
        {
            promptCanvas.SetActive(false);
        }

        if (changePlayerCanvas != null)
        {
            changePlayerCanvas.SetActive(true);
        }
    }

    private void CerrarMenu()
    {
        if (!menuAbierto)
        {
            return;
        }

        menuAbierto = false;
        PlayerCamera.SetCursorVisible(false);

        if (changePlayerCanvas != null)
        {
            changePlayerCanvas.SetActive(false);
        }
    }

    public void ForceClose()
    {
        CerrarMenu();

        if (puedeInteractuar && promptCanvas != null)
        {
            promptCanvas.SetActive(true);
        }
    }

    public void ElegirGato()
    {
        ElegirPersonaje(0);
    }

    public void ElegirPerro()
    {
        ElegirPersonaje(1);
    }

    public void ElegirConejo()
    {
        ElegirPersonaje(2);
    }

    private void ElegirPersonaje(int index)
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.LocalClient == null)
        {
            return;
        }

        NetworkObject miJugador = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (miJugador == null)
        {
            return;
        }

        PlayerAvatar avatar = miJugador.GetComponent<PlayerAvatar>();
        if (avatar != null)
        {
            avatar.CambiarPersonaje(index);
        }

        ForceClose();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!EsMiJugador(other))
        {
            return;
        }

        puedeInteractuar = true;

        if (!menuAbierto && promptCanvas != null)
        {
            promptCanvas.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!EsMiJugador(other))
        {
            return;
        }

        puedeInteractuar = false;

        if (promptCanvas != null)
        {
            promptCanvas.SetActive(false);
        }

        CerrarMenu();
    }

    private bool EsMiJugador(Collider other)
    {
        NetworkObject netObj = other.GetComponentInParent<NetworkObject>();
        if (netObj == null)
        {
            return false;
        }

        return netObj.IsPlayerObject && netObj.IsOwner;
    }
}
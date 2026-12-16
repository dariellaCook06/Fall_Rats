using UnityEngine;
using Unity.Netcode;

public class LobbyAviso : MonoBehaviour
{
    public GameObject canvasAviso;
    public AudioClip sonidoBoton;
    private bool mostrado = false;

    private void Start()
    {
        if (canvasAviso != null)
            canvasAviso.SetActive(false);
    }

    private void Update()
    {
        if (mostrado) return;
        if (NetworkManager.Singleton == null) return;
        if (!NetworkManager.Singleton.IsHost && !NetworkManager.Singleton.IsConnectedClient) return;
        if (NetworkManager.Singleton.LocalClient == null ||
            NetworkManager.Singleton.LocalClient.PlayerObject == null) return;

        if (canvasAviso != null)
            canvasAviso.SetActive(true);

        PlayerCamera.SetCursorVisible(true);
        mostrado = true;
    }

    public void CerrarAviso()
    {
        if (sonidoBoton != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
                audio.PlayOneShot(sonidoBoton);
        }

        if (canvasAviso != null)
            canvasAviso.SetActive(false);

        PlayerCamera.SetCursorVisible(false);
    }
}
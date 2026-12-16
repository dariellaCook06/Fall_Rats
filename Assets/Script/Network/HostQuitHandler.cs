using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HostQuitHandler : MonoBehaviour
{
    void Update()
    {
        // Si NO soy el host (soy cliente) y pierdo la conexión con el servidor...
        if (!NetworkManager.Singleton.IsHost && !NetworkManager.Singleton.IsConnectedClient)
        {
            // ¡Cargamos la escena del Menú!
            SceneManager.LoadScene("Menu");
        }
    }
}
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
            // Comprobar cuál es la escena actual
            string escenaActual = SceneManager.GetActiveScene().name;

            // Solo cargar el menú si estamos en una escena de minijuego
            if (escenaActual == "FallAtrapaHuevo" || escenaActual == "FallPlatform" || escenaActual == "FallCarrera")
            {
                // ¡Cargamos la escena del Menú!
                SceneManager.LoadScene("Menu");
            }
        }
    }
}
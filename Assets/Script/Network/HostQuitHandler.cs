using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HostQuitHandler : MonoBehaviour
{
    void Update()
    {
        if (NetworkManager.Singleton == null) return;

        if (!NetworkManager.Singleton.IsHost && !NetworkManager.Singleton.IsConnectedClient)
        {
            if (SceneManager.GetActiveScene().name != "Menu")
            {
                NetworkManager.Singleton.Shutdown();
                SceneManager.LoadScene("Menu");
            }
        }
    }
}
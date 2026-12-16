using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HostQuitHandler : MonoBehaviour
{
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private string lobbySceneName = "Lobby";
    [SerializeField]
    private List<string> targetScenes = new List<string>
    {
        "FallAtrapaHuevo",
        "FallCarrera",
        "FallPlatform"
    };

    void Update()
    {
        if (NetworkManager.Singleton == null) return;

        string activeScene = SceneManager.GetActiveScene().name;
        if (!targetScenes.Contains(activeScene)) return;

        bool hasActiveSession = NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsConnectedClient;

        if (!hasActiveSession && activeScene != menuSceneName)
        {
            NetworkManager.Singleton.Shutdown();
            SceneManager.LoadScene(menuSceneName);
        }
    }

    public void LeaveToMenu()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        if (SceneManager.GetActiveScene().name != menuSceneName)
        {
            SceneManager.LoadScene(menuSceneName);
        }
    }

    public bool IsInLobby()
    {
        return SceneManager.GetActiveScene().name == lobbySceneName;
    }
}
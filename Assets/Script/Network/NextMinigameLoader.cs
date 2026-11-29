using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NextMinigameLoader : MonoBehaviour
{
    public string[] minigameScenes =
    {
        "FallAtrapaHuevo",
        "FallPlatform",
        "FallCarrera"
    };

    public string rankingSceneName = "ShowRanking";
    public string lobbySceneName = "Lobby";

    private readonly List<string> playedScenes = new List<string>();

    public void ResetCycle()
    {
        // Reiniciamos la lista de minijuegos jugados
        playedScenes.Clear();
    }

    public void LoadLobby()
    {
        // Comprobamos si somos el servidor y podemos cambiar de escena
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || NetworkManager.Singleton.SceneManager == null)
        {
            return;
        }

        // Reiniciamos la lista de minijuegos jugados
        playedScenes.Clear();

        // Cargamos la escena del lobby
        NetworkManager.Singleton.SceneManager.LoadScene(lobbySceneName, LoadSceneMode.Single);
    }

    public void LoadRandomMinigame()
    {
        // Comprobamos si somos el servidor y podemos cambiar de escena
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || NetworkManager.Singleton.SceneManager == null)
        {
            return;
        }

        // Guardamos el nombre de la escena actual
        string currentScene = SceneManager.GetActiveScene().name;

        // Reiniciamos el ciclo si estamos en el ranking o en el lobby
        if (currentScene == rankingSceneName || currentScene == lobbySceneName)
        {
            playedScenes.Clear();
        }

        // Guardamos el minijuego actual si todavía no está en la lista
        if (IsMinigameScene(currentScene) && !playedScenes.Contains(currentScene))
        {
            playedScenes.Add(currentScene);
        }

        // Creamos una lista con los minijuegos que todavía no se han jugado
        List<string> remaining = new List<string>();
        foreach (string scene in minigameScenes)
        {
            // Comprobamos que el nombre de la escena no esté vacío
            if (string.IsNullOrWhiteSpace(scene))
            {
                continue;
            }

            // Añadimos los minijuegos que todavía no se han jugado y no son la escena actual
            if (!playedScenes.Contains(scene) && scene != currentScene)
            {
                remaining.Add(scene);
            }
        }

        // Comprobamos si ya se han jugado todos los minijuegos
        if (remaining.Count == 0)
        {
            // Reiniciamos el ciclo y cargamos la escena del ranking
            playedScenes.Clear();
            NetworkManager.Singleton.SceneManager.LoadScene(rankingSceneName, LoadSceneMode.Single);
            return;
        }

        // Elegimos un minijuego aleatorio de los que quedan
        string nextScene = remaining[Random.Range(0, remaining.Count)];
        playedScenes.Add(nextScene);

        // Cargamos el siguiente minijuego
        NetworkManager.Singleton.SceneManager.LoadScene(nextScene, LoadSceneMode.Single);
    }

    private bool IsMinigameScene(string sceneName)
    {
        // Comprobamos si la escena pertenece a la lista de minijuegos
        foreach (string scene in minigameScenes)
        {
            if (scene == sceneName)
            {
                return true;
            }
        }

        return false;
    }
}
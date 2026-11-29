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

    // Guardamos los minijuegos jugados para mantener la lista entre cambios de escena
    private static readonly List<string> playedScenes = new List<string>();

    // Evitamos que se soliciten varias cargas de escena seguidas
    private static bool isTransitioning;
    private static float lastLoadTime = -999f;
    private const float TransitionTimeout = 10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitStatics()
    {
        // Reiniciamos los valores al iniciar el juego
        playedScenes.Clear();
        isTransitioning = false;
        lastLoadTime = -999f;

        // Nos suscribimos al evento de carga de escenas
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Indicamos que el cambio de escena ha terminado
        isTransitioning = false;
    }

    public void ResetCycle()
    {
        // Reiniciamos la lista de minijuegos jugados
        playedScenes.Clear();
    }

    public void LoadLobby()
    {
        // Comprobamos si podemos cambiar de escena
        if (!CanChangeScene())
        {
            return;
        }

        // Reiniciamos la lista y cargamos el lobby
        playedScenes.Clear();
        Load(lobbySceneName);
    }

    public void LoadRandomMinigame()
    {
        // Comprobamos si podemos cambiar de escena
        if (!CanChangeScene())
        {
            return;
        }

        // Evitamos solicitar otra carga si ya hay una en curso
        if (isTransitioning && Time.unscaledTime - lastLoadTime < TransitionTimeout)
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
            // Reiniciamos el ciclo y cargamos el ranking
            playedScenes.Clear();
            Load(rankingSceneName);
            return;
        }

        // Elegimos un minijuego aleatorio de los que quedan
        string nextScene = remaining[Random.Range(0, remaining.Count)];
        playedScenes.Add(nextScene);

        // Cargamos el siguiente minijuego
        Load(nextScene);
    }

    private bool CanChangeScene()
    {
        // Comprobamos si existe el NetworkManager, somos el servidor y tenemos el gestor de escenas
        return NetworkManager.Singleton != null
            && NetworkManager.Singleton.IsServer
            && NetworkManager.Singleton.SceneManager != null;
    }

    private void Load(string sceneName)
    {
        // Indicamos que empieza el cambio de escena y guardamos el tiempo
        isTransitioning = true;
        lastLoadTime = Time.unscaledTime;

        // Cargamos la escena indicada
        NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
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
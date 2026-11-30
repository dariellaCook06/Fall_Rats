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

    [Tooltip("Escena que se juega para desempatar")]
    public string tieBreakSceneName = "FallPlatform";

    private static readonly List<string> playedScenes = new List<string>();
    private static bool isTransitioning;
    private static float lastLoadTime = -999f;
    private static bool tieBreakPending;

    private const float TransitionTimeout = 10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitStatics()
    {
        playedScenes.Clear();
        isTransitioning = false;
        lastLoadTime = -999f;
        tieBreakPending = false;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isTransitioning = false;
    }

    public static bool IsTieBreak()
    {
        return tieBreakPending;
    }

    public void ResetCycle()
    {
        playedScenes.Clear();
        tieBreakPending = false;
    }

    public void LoadLobby()
    {
        if (!CanChangeScene()) return;

        playedScenes.Clear();
        tieBreakPending = false;
        Load(lobbySceneName);
    }

    public void LoadRanking()
    {
        if (!CanChangeScene()) return;

        playedScenes.Clear();
        tieBreakPending = false;
        Load(rankingSceneName);
    }

    public void LoadRandomMinigame()
    {
        if (!CanChangeScene()) return;

        if (isTransitioning && Time.unscaledTime - lastLoadTime < TransitionTimeout)
        {
            return;
        }

        string currentScene = SceneManager.GetActiveScene().name;

        if (currentScene == rankingSceneName || currentScene == lobbySceneName)
        {
            playedScenes.Clear();
        }

        if (IsMinigameScene(currentScene) && !playedScenes.Contains(currentScene))
        {
            playedScenes.Add(currentScene);
        }

        List<string> remaining = new List<string>();
        foreach (string scene in minigameScenes)
        {
            if (string.IsNullOrWhiteSpace(scene)) continue;

            if (!playedScenes.Contains(scene) && scene != currentScene)
            {
                remaining.Add(scene);
            }
        }

        if (remaining.Count == 0)
        {
            playedScenes.Clear();

            // Si hay empate, vamos al desempate, si no, al ranking
            if (HasTieForFirstPlace())
            {
                tieBreakPending = true;
                Load(tieBreakSceneName);
            }
            else
            {
                Load(rankingSceneName);
            }
            return;
        }

        string nextScene = remaining[Random.Range(0, remaining.Count)];
        playedScenes.Add(nextScene);
        Load(nextScene);
    }

    // comprobamos cuantos jugadores empataron
    private bool HasTieForFirstPlace()
    {
        if (NetworkManager.Singleton == null) return false;

        int best = int.MinValue;
        int tied = 0;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;

            PlayerController player = client.PlayerObject.GetComponentInParent<PlayerController>();
            if (player == null) continue;

            int points = player.points.Value;

            if (points > best)
            {
                best = points;
                tied = 1;
            }
            else if (points == best)
            {
                tied++;
            }
        }

        return tied > 1;
    }

    private bool CanChangeScene()
    {
        return NetworkManager.Singleton != null
            && NetworkManager.Singleton.IsServer
            && NetworkManager.Singleton.SceneManager != null;
    }

    private void Load(string sceneName)
    {
        isTransitioning = true;
        lastLoadTime = Time.unscaledTime;
        NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private bool IsMinigameScene(string sceneName)
    {
        foreach (string scene in minigameScenes)
        {
            if (scene == sceneName) return true;
        }

        return false;
    }
}
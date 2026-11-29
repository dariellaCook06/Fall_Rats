using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CanvasPointPlayerUI : NetworkBehaviour
{
    [Header("Referencias")]
    public PlayerController playerController;
    public GameObject pointsCanvasRoot;
    public TextMeshProUGUI pointsText;

    [Header("Escena del Lobby (no se muestra aquí)")]
    public string lobbySceneName = "Lobby";

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponentInParent<PlayerController>();
        }

        if (pointsCanvasRoot != null)
        {
            pointsCanvasRoot.SetActive(false);
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
        {
            if (pointsCanvasRoot != null)
            {
                pointsCanvasRoot.SetActive(false);
            }

            return;
        }

        SceneManager.activeSceneChanged += OnSceneChanged;

        if (playerController != null)
        {
            playerController.points.OnValueChanged += OnPointsChanged;
            RefreshPointsText(playerController.points.Value);
        }

        RefreshVisibility(SceneManager.GetActiveScene().name);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        if (IsOwner)
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;

            if (playerController != null)
            {
                playerController.points.OnValueChanged -= OnPointsChanged;
            }
        }

        if (pointsCanvasRoot != null)
        {
            pointsCanvasRoot.SetActive(false);
        }
    }

    private void OnSceneChanged(Scene previousScene, Scene nextScene)
    {
        RefreshVisibility(nextScene.name);
    }

    private void RefreshVisibility(string currentSceneName)
    {
        if (!IsOwner || pointsCanvasRoot == null)
        {
            return;
        }

        bool isLobby = (currentSceneName == lobbySceneName);
        pointsCanvasRoot.SetActive(!isLobby);
    }

    private void OnPointsChanged(int previousValue, int newValue)
    {
        RefreshPointsText(newValue);
    }

    private void RefreshPointsText(int currentPoints)
    {
        if (pointsText != null)
        {
            pointsText.text = currentPoints.ToString();
        }
    }
}
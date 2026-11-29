using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PointPlayerView : NetworkBehaviour
{
    public static PointPlayerView Instance;

    public Canvas canvasPointPlayer;
    public TextMeshProUGUI countPointText;
    public string prefix = "Puntos: ";

    private PlayerController localPlayer;

    private void Awake()
    {
        // Comprobamos si ya existe otra instancia
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Guardamos la instancia y evitamos que se destruya al cambiar de escena
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Buscamos el Canvas si no está asignado
        if (canvasPointPlayer == null)
        {
            canvasPointPlayer = GetComponent<Canvas>();
        }

        // Mostramos el Canvas y reiniciamos los puntos
        ShowCanvas();
        UpdatePointsText(0);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Nos suscribimos al cambio de escena y buscamos al jugador local
        SceneManager.sceneLoaded += OnSceneLoaded;
        ConnectToLocalPlayer();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Dejamos de escuchar el cambio de escena y desconectamos al jugador
        SceneManager.sceneLoaded -= OnSceneLoaded;
        DisconnectFromLocalPlayer();
        UpdatePointsText(0);
    }

    private void OnDestroy()
    {
        // Dejamos de escuchar el cambio de escena y desconectamos al jugador
        SceneManager.sceneLoaded -= OnSceneLoaded;
        DisconnectFromLocalPlayer();

        // Reiniciamos la instancia si es este objeto
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Mostramos el Canvas y volvemos a buscar al jugador local
        ShowCanvas();
        ConnectToLocalPlayer();
    }

    public void RegisterLocalPlayer(PlayerController controller)
    {
        // Comprobamos que el jugador exista y sea el local
        if (controller == null || !controller.IsOwner)
        {
            return;
        }

        // Desconectamos al jugador anterior y guardamos el nuevo
        DisconnectFromLocalPlayer();
        localPlayer = controller;
        localPlayer.points.OnValueChanged += OnPointsChanged;

        // Mostramos el Canvas y actualizamos sus puntos
        ShowCanvas();
        UpdatePointsText(localPlayer.points.Value);
    }

    public void UnregisterLocalPlayer(PlayerController controller)
    {
        // Comprobamos si el jugador es el que tenemos guardado
        if (controller != null && controller == localPlayer)
        {
            DisconnectFromLocalPlayer();
            UpdatePointsText(0);
        }
    }

    private void ConnectToLocalPlayer()
    {
        // Comprobamos si ya tenemos conectado al jugador local
        if (localPlayer != null && localPlayer.IsOwner)
        {
            UpdatePointsText(localPlayer.points.Value);
            return;
        }

        // Comprobamos si existe el NetworkManager y el cliente local
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.LocalClient == null)
        {
            UpdatePointsText(0);
            return;
        }

        // Buscamos el objeto del jugador local
        NetworkObject localPlayerObj = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (localPlayerObj == null)
        {
            UpdatePointsText(0);
            return;
        }

        // Buscamos el controlador del jugador
        PlayerController controller = localPlayerObj.GetComponent<PlayerController>();
        if (controller == null)
        {
            controller = localPlayerObj.GetComponentInChildren<PlayerController>();
        }

        // Comprobamos si hemos encontrado al jugador local
        if (controller != null && controller.IsOwner)
        {
            RegisterLocalPlayer(controller);
        }
        else
        {
            UpdatePointsText(0);
        }
    }

    private void DisconnectFromLocalPlayer()
    {
        // Dejamos de escuchar los cambios de puntos del jugador
        if (localPlayer != null)
        {
            localPlayer.points.OnValueChanged -= OnPointsChanged;
            localPlayer = null;
        }
    }

    private void OnPointsChanged(int previousValue, int newValue)
    {
        // Actualizamos el texto cuando cambian los puntos
        UpdatePointsText(newValue);
    }

    private void ShowCanvas()
    {
        // Comprobamos si tenemos el Canvas asignado
        if (canvasPointPlayer == null)
        {
            return;
        }

        // Activamos el Canvas
        canvasPointPlayer.gameObject.SetActive(true);
        canvasPointPlayer.enabled = true;
    }

    private void UpdatePointsText(int currentPoints)
    {
        // Actualizamos el texto con los puntos actuales
        if (countPointText != null)
        {
            countPointText.text = prefix + currentPoints;
        }
    }
}
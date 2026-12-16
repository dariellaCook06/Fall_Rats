using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class StartScript : NetworkBehaviour
{
    public Canvas startCanvas;
    public GameObject PanelStart;
    public Button beginButton;
    public TextMeshProUGUI readyButtonText;
    public TextMeshProUGUI playersCounterText;
    public NextMinigameLoader nextMinigameLoader;

    //arrastra aquí el TMP_InputField donde el jugador escribe su nombre.
    public TMP_InputField nameInput;

    public AudioClip sonidoReadyExit;
    public AudioClip sonidoBegin;

    private int readyCount = 0;
    private bool isReady = false;
    private bool isStarting = false;
    private int lastTotal = -1;

    private void Awake()
    {
        if (startCanvas == null)
            startCanvas = GetComponent<Canvas>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        isStarting = false;
        readyCount = 0;
        isReady = false;

        HideStartCanvas();

        if (readyButtonText != null)
            readyButtonText.text = "Ready";

        if (beginButton != null)
        {
            beginButton.gameObject.SetActive(IsServer);
            beginButton.interactable = false;
        }

        RefreshText();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        readyCount = 0;
        isReady = false;
        isStarting = false;
    }

    public void ShowStartCanvas()
    {
        if (startCanvas != null)
            startCanvas.enabled = true;

        if (PanelStart != null)
            PanelStart.SetActive(true);
    }

    public void HideStartCanvas()
    {
        if (PanelStart != null)
            PanelStart.SetActive(false);

        if (startCanvas != null)
            startCanvas.enabled = false;
    }

    public void Ready()
    {
        if (!IsSpawned || isStarting) return;

        ReproducirSonido(sonidoReadyExit);

        //guarda el nombre escrito antes de marcar el Ready.
        SubmitPlayerName();

        isReady = !isReady;
        if (readyButtonText != null)
            readyButtonText.text = isReady ? "Quitar Ready" : "Ready";

        AddReadyServerRpc(isReady ? 1 : -1);
    }

    // Busca tu Player local y le manda el nombre al servidor.
    private void SubmitPlayerName()
    {
        if (nameInput == null || string.IsNullOrWhiteSpace(nameInput.text)) return;

        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (PlayerController player in players)
        {
            if (!player.IsOwner) continue;

            player.SetPlayerNameServerRpc(new FixedString32Bytes(nameInput.text.Trim()));
            break;
        }
    }

    public void Begin()
    {
        if (!IsServer || !IsSpawned || isStarting) return;

        int total = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 0;
        if (total < 2 || readyCount < total) return;

        ReproducirSonido(sonidoBegin);

        isStarting = true;
        if (beginButton != null)
            beginButton.interactable = false;

        StartCoroutine(BeginAfterDelay());
    }

    private IEnumerator BeginAfterDelay()
    {
        yield return new WaitForSeconds(0.7f);

        // Cierra el panel y devuelve el cursor antes de cambiar de escena
        CloseStartUiClientRpc();

        // Cada partida empieza en 0 puntos. NO se toca durante los minijuegos.
        if (NetworkManager.Singleton != null)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                NetworkObject po = client.PlayerObject;
                if (po == null || !po.CompareTag("Player"))
                {
                    continue;
                }

                PlayerController pc = po.GetComponentInParent<PlayerController>();
                if (pc != null)
                {
                    pc.ResetPoints();
                }
            }
        }

        if (nextMinigameLoader != null)
        {
            nextMinigameLoader.LoadRandomMinigame();
        }
    }

    public void Exit()
    {
        ReproducirSonido(sonidoReadyExit);

        HideStartCanvas();

        // Cierra también la zona (si no, se queda el cursor suelto y el "T" roto).
        ZonaPulsaT zona = FindFirstObjectByType<ZonaPulsaT>();
        if (zona != null)
        {
            zona.ForceClose();
        }
        else
        {
            PlayerCamera.SetCursorVisible(false);
        }
    }

    void ReproducirSonido(AudioClip clip)
    {
        if (clip != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(clip);
            }
        }
    }

    // Se ejecuta en el Host y en todos los clients al dar Begin.
    [Rpc(SendTo.Everyone)]
    private void CloseStartUiClientRpc()
    {
        HideStartCanvas();

        // Cierra también la zona
        ZonaPulsaT zona = FindFirstObjectByType<ZonaPulsaT>();
        if (zona != null)
        {
            zona.ForceClose();
        }
        else
        {
            PlayerCamera.SetCursorVisible(false);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void AddReadyServerRpc(int delta)
    {
        if (!IsServer || !IsSpawned || NetworkManager.Singleton == null || isStarting) return;

        int total = NetworkManager.Singleton.ConnectedClientsIds.Count;
        readyCount = Mathf.Clamp(readyCount + delta, 0, total);

        bool canStart = total >= 2 && readyCount >= total;
        SyncUIClientRpc(readyCount, total, canStart);
    }

    [ClientRpc]
    private void SyncUIClientRpc(int ready, int total, bool canStart)
    {
        if (playersCounterText != null)
            playersCounterText.text = $"{ready}/{total}";

        if (beginButton != null)
            beginButton.interactable = IsServer && canStart && !isStarting;
    }

    private void RefreshText()
    {
        int total = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 0;
        if (playersCounterText != null)
            playersCounterText.text = $"{readyCount}/{total}";
    }

    void Update()
    {
        if (!IsServer || !IsSpawned || NetworkManager.Singleton == null)
            return;

        int total = NetworkManager.Singleton.ConnectedClientsIds.Count;

        if (total == lastTotal)
            return;

        lastTotal = total;
        readyCount = Mathf.Clamp(readyCount, 0, total);
        bool canStart = total >= 2 && readyCount >= total;
        SyncUIClientRpc(readyCount, total, canStart);
    }
}
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject panelConexion;
    public TMP_InputField campoIP;

    public TMP_InputField campoNombre;

    public TextMeshProUGUI textoAvisoNombre;

    public TextMeshProUGUI textoIPHost;

    public string menuSceneName = "Menu";

    public AudioClip sonidoClic;

    private string ip = "127.0.0.1";
    private string nombrePendiente = "";
    private bool nombreEnviado = false;
    private bool isSubscribed = false;
    private bool estoyIntentandoConectar = false;

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        TrySubscribe();

        if (NetworkManager.Singleton.IsConnectedClient)
        {
            estoyIntentandoConectar = false;

            if (panelConexion != null)
            {
                panelConexion.SetActive(false);
            }

            // Enviamos el nombre al Player local una vez esté conectado y spawneado
            if (!nombreEnviado && !string.IsNullOrWhiteSpace(nombrePendiente))
            {
                EnviarNombreJugadorLocal();
            }
        }
    }

    public void Host()
    {
        ReproducirSonido();

        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.IsListening || NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsServer)
        {
            return;
        }

        //comprobar que el nombre sea obligatorio antes de iniciar Host
        if (!ValidarNombreObligatorio())
        {
            return;
        }

        TrySubscribe();

        var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        if (transport != null)
        {
            transport.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
            Debug.Log("Configurando Host en puerto 7777 y escuchando en 0.0.0.0 (todas las interfaces)");
        }

        NetworkManager.Singleton.StartHost();

        MostrarIPHost(GetLocalIPAddress());
    }

    public void Join()
    {
        ReproducirSonido();

        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        //comprobar que el nombre sea obligatorio antes de unirse como Cliente
        if (!ValidarNombreObligatorio())
        {
            return;
        }

        TrySubscribe();

        if (campoIP != null && campoIP.text.Trim() != "")
        {
            ip = campoIP.text.Trim();
        }

        var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        if (transport != null)
        {
            transport.SetConnectionData(ip, 7777);
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = 8;
            Debug.Log($"Conectando a {ip}:7777 (Timeout: 8s)");
        }

        estoyIntentandoConectar = true;
        NetworkManager.Singleton.StartClient();
    }

    void ReproducirSonido()
    {
        if (sonidoClic != null)
        {
            GetComponent<AudioSource>().PlayOneShot(sonidoClic);
        }
    }

    public void LeaveLobby()
    {
        // Si no existe el NetworkManager, salimos para evitar errores
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        // Si estamos conectados (como host o cliente), cerramos la red
        if (NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // Decidimos a qué escena queremos volver
        string escenaDestino = menuSceneName;

        if (string.IsNullOrWhiteSpace(escenaDestino) || escenaDestino == "MainMenu")
        {
            escenaDestino = "Menu";
        }
        else
        {
            escenaDestino = escenaDestino.Trim();
        }

        // Comprobamos si ya estamos en esa escena
        string escenaActual = SceneManager.GetActiveScene().name;
        if (escenaActual == escenaDestino)
        {
            return;
        }

        // Si la escena existe en los Build Profiles, la cargamos
        if (Application.CanStreamedLevelBeLoaded(escenaDestino))
        {
            SceneManager.LoadScene(escenaDestino, LoadSceneMode.Single);
        }
        else
        {
            Debug.LogWarning("La escena '" + escenaDestino + "' no está añadida a File -> Build Profiles");
        }
    }

    // Ponemos el nombre obligatorio
    private bool ValidarNombreObligatorio()
    {
        if (campoNombre == null)
        {
            Debug.LogWarning("Falta asignar campoNombre en el Inspector.");
            return false;
        }

        string nombreLimpio = campoNombre.text.Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            Debug.LogWarning("Debes introducir un nombre antes de darle a Host o Join.");
            if (textoAvisoNombre != null)
            {
                textoAvisoNombre.text = "Escribe un nombre antes de continuar";
            }

            campoNombre.ActivateInputField();
            return false;
        }

        if (textoAvisoNombre != null)
        {
            textoAvisoNombre.text = "";
        }

        nombrePendiente = nombreLimpio;
        nombreEnviado = false;
        return true;
    }

    // Busca el PlayerController local y manda el nombre al servidor
    private void EnviarNombreJugadorLocal()
    {
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (PlayerController player in players)
        {
            if (!player.IsOwner || !player.IsSpawned)
            {
                continue;
            }

            player.SetPlayerNameServerRpc(new FixedString32Bytes(nombrePendiente));
            nombreEnviado = true;
            break;
        }
    }

    private void MostrarIPHost(string ipLocal)
    {
        string mensaje = $"Tu IP: {ipLocal}  (puerto 7777)";

        if (textoIPHost != null)
        {
            textoIPHost.text = mensaje;
        }
        else if (campoIP != null)
        {
            campoIP.text = ipLocal;
        }

        Debug.Log($"{mensaje} -> pásasela al cliente para que se conecte");
    }

    private string GetLocalIPAddress()
    {
        try
        {
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    string ipStr = ip.ToString();
                    if (!ipStr.StartsWith("127."))
                    {
                        return ipStr;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"No se pudo obtener la IP local: {e.Message}");
        }

        return "127.0.0.1";
    }

    private void TrySubscribe()
    {
        if (isSubscribed || NetworkManager.Singleton == null)
        {
            return;
        }

        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed || NetworkManager.Singleton == null)
        {
            return;
        }

        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
        isSubscribed = false;
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost)
        {
            return;
        }

        if (clientId == NetworkManager.ServerClientId || clientId == NetworkManager.Singleton.LocalClientId)
        {
            nombreEnviado = false;

            if (panelConexion != null)
            {
                panelConexion.SetActive(true);
            }

            if (estoyIntentandoConectar)
            {
                estoyIntentandoConectar = false;

                if (textoAvisoNombre != null)
                {
                    textoAvisoNombre.text = "No se pudo conectar";
                }

                return;
            }

            string targetScene = string.IsNullOrWhiteSpace(menuSceneName) || menuSceneName == "MainMenu" ? "Menu" : menuSceneName.Trim();

            if (SceneManager.GetActiveScene().name != targetScene)
            {
                if (Application.CanStreamedLevelBeLoaded(targetScene))
                {
                    SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
                }
                else
                {
                    Debug.LogWarning($"La escena '{targetScene}' no está añadida a File > Build Profiles");
                }
            }
        }
    }
}
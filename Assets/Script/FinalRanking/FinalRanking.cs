using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FinalRanking : NetworkBehaviour
{
    // Guardamos el nombre y los puntos de cada jugador
    private struct PlayerRankingData
    {
        public string playerName;
        public int points;
    }

    public TextMeshProUGUI firstPlayerText;
    public TextMeshProUGUI firstScoreText;

    public TextMeshProUGUI secondPlayerText;
    public TextMeshProUGUI secondScoreText;

    public TextMeshProUGUI thirdPlayerText;
    public TextMeshProUGUI thirdScoreText;

    public TextMeshProUGUI othersRankingText;

    public Button returnLobbyButton;
    public GameObject textoEspera;
    public string lobbySceneName = "Lobby";

    public AudioClip sonidoFinal;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Añadimos la función al botón para volver al lobby
        if (returnLobbyButton != null)
        {
            returnLobbyButton.onClick.RemoveListener(OnReturnLobbyClicked);
            returnLobbyButton.onClick.AddListener(OnReturnLobbyClicked);
        }

        // El botón solo lo ve el host y el texto de espera solo los clientes
        bool esHost = IsHost;
        if (returnLobbyButton != null)
        {
            returnLobbyButton.gameObject.SetActive(esHost);
        }
        if (textoEspera != null)
        {
            textoEspera.SetActive(!esHost);
        }

        ReproducirSonidoFinal();

        // Actualizamos el ranking al aparecer el objeto en la red
        UpdateRankingUI();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Quitamos la función del botón al desaparecer el objeto de la red
        if (returnLobbyButton != null)
        {
            returnLobbyButton.onClick.RemoveListener(OnReturnLobbyClicked);
        }
    }

    private void OnDestroy()
    {
        // Quitamos la función del botón al destruir el objeto
        if (returnLobbyButton != null)
        {
            returnLobbyButton.onClick.RemoveListener(OnReturnLobbyClicked);
        }
    }

    private void Start()
    {
        ReproducirSonidoFinal();

        // Actualizamos el ranking al iniciar
        UpdateRankingUI();
    }

    private void ReproducirSonidoFinal()
    {
        if (sonidoFinal == null)
        {
            return;
        }

        AudioSource audio = GetComponent<AudioSource>();
        if (audio == null)
        {
            return;
        }

        if (audio.loop)
        {
            if (!audio.isPlaying || audio.clip != sonidoFinal)
            {
                audio.clip = sonidoFinal;
                audio.Play();
            }
        }
        else
        {
            audio.PlayOneShot(sonidoFinal);
        }
    }

    public void OnReturnLobbyClicked()
    {
        // Comprobamos si somos el servidor o un cliente
        if (IsServer)
        {
            LoadLobbyScene();
        }
        else if (IsClient)
        {
            RequestReturnLobbyServerRpc();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestReturnLobbyServerRpc()
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Cargamos la escena del lobby
        LoadLobbyScene();
    }

    private void LoadLobbyScene()
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Cargamos el lobby utilizando el gestor de escenas de la red
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(lobbySceneName, LoadSceneMode.Single);
        }
        else
        {
            // Cargamos el lobby directamente si no tenemos el gestor de escenas de la red
            SceneManager.LoadScene(lobbySceneName);
        }
    }

    public void UpdateRankingUI()
    {
        // Creamos la lista donde guardaremos los datos de los jugadores
        List<PlayerRankingData> rankingList = new List<PlayerRankingData>();

        // Comprobamos si tenemos el gestor de objetos de la red
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SpawnManager != null)
        {
            // Recorremos los objetos que están activos en la red
            foreach (NetworkObject netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
            {
                // Comprobamos que el objeto exista y sea un jugador
                if (netObj == null || !netObj.CompareTag("Player"))
                {
                    continue;
                }

                // Buscamos el controlador del jugador
                PlayerController player = netObj.GetComponentInParent<PlayerController>();
                if (player == null)
                {
                    continue;
                }

                // Guardamos el nombre del jugador y ponemos uno por defecto si está vacío
                string chosenName = player.playerName.Value.ToString();
                if (string.IsNullOrWhiteSpace(chosenName))
                {
                    chosenName = $"Jugador {player.OwnerClientId}";
                }

                // Guardamos los datos del jugador en la lista
                PlayerRankingData data = new PlayerRankingData();
                data.playerName = chosenName;
                data.points = player.points.Value;

                rankingList.Add(data);
            }
        }

        // Ordenamos los jugadores de mayor a menor puntuación
        SortRankingDescending(rankingList);

        // Colocamos los tres primeros jugadores en sus respectivos espacios
        SetTopThreeSlot(0, firstPlayerText, firstScoreText, rankingList);
        SetTopThreeSlot(1, secondPlayerText, secondScoreText, rankingList);
        SetTopThreeSlot(2, thirdPlayerText, thirdScoreText, rankingList);

        // Comprobamos si hay más jugadores aparte de los tres primeros
        if (othersRankingText != null)
        {
            if (rankingList.Count <= 3)
            {
                othersRankingText.text = string.Empty;
            }
            else
            {
                // Guardamos el texto del resto de jugadores
                string remainingText = string.Empty;

                // Recorremos los jugadores que quedan en el ranking
                for (int i = 3; i < rankingList.Count; i++)
                {
                    if (i > 3)
                    {
                        remainingText = remainingText + "\n";
                    }

                    // Añadimos la posición, el nombre y los puntos de cada jugador
                    remainingText = remainingText + (i + 1) + ". " + rankingList[i].playerName + " - " + rankingList[i].points + " pts";
                }

                // Mostramos el resto del ranking
                othersRankingText.text = remainingText;
            }
        }
    }

    private void SortRankingDescending(List<PlayerRankingData> rankingList)
    {
        // Recorremos los jugadores para ordenarlos por puntuación
        for (int i = 0; i < rankingList.Count; i++)
        {
            for (int j = i + 1; j < rankingList.Count; j++)
            {
                // Comprobamos si el siguiente jugador tiene más puntos
                if (rankingList[j].points > rankingList[i].points)
                {
                    // Intercambiamos las posiciones de los jugadores
                    PlayerRankingData temp = rankingList[i];
                    rankingList[i] = rankingList[j];
                    rankingList[j] = temp;
                }
            }
        }
    }

    private void SetTopThreeSlot(
        int index,
        TextMeshProUGUI nameText,
        TextMeshProUGUI scoreText,
        List<PlayerRankingData> rankingList
    )
    {
        // Comprobamos si existe un jugador en esa posición
        if (index < rankingList.Count)
        {
            // Mostramos el nombre del jugador
            if (nameText != null)
            {
                nameText.text = rankingList[index].playerName;
            }

            // Mostramos los puntos del jugador
            if (scoreText != null)
            {
                scoreText.text = rankingList[index].points.ToString();
            }
        }
        else
        {
            // Mostramos valores por defecto si no hay ningún jugador en esa posición
            if (nameText != null)
            {
                nameText.text = "-";
            }

            if (scoreText != null)
            {
                scoreText.text = "0";
            }
        }
    }
}
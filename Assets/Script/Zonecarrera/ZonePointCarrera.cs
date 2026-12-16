using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class ZonePointCarrera : NetworkBehaviour
{
    public NextMinigameLoader nextMinigameLoader;
    public Transform respawnFinish;
    public float delayBeforeNextScene = 2f;

    [Header("Tiempo de la carrera")]
    public int raceSeconds = 120;
    public TextMeshProUGUI timerText;

    [Header("Inicio del temporizador")]
    public LayerMask groundMask;

    public AudioClip sonidoPerder;
    public AudioClip sonidoGanar;

    public NetworkVariable<int> timeLeft = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> timerStarted = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private List<ulong> finishedClients = new List<ulong>();
    private int totalPlayersAtStart = 0;
    private bool roundFinished = false;
    private float elapsed;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos los datos de la ronda
        roundFinished = false;
        finishedClients.Clear();
        totalPlayersAtStart = 0;
        elapsed = 0f;

        // Comprobamos si somos el servidor
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        // Contamos los jugadores que hay en la partida
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.CompareTag("Player"))
                totalPlayersAtStart++;
        }

        // Indicamos el tiempo inicial de la carrera
        timeLeft.Value = raceSeconds;

        // Mantenemos el temporizador detenido
        timerStarted.Value = false;
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas y limpiamos los datos
        StopAllCoroutines();
        finishedClients.Clear();
        totalPlayersAtStart = 0;

        // Cerramos la ronda y reiniciamos el tiempo
        roundFinished = true;
        elapsed = 0f;
    }

    private void Update()
    {
        // Actualizamos el texto del temporizador
        UpdateTimerText();

        // Comprobamos si podemos actualizar la ronda
        if (!IsServer || !IsSpawned || roundFinished)
            return;

        // Comprobamos si todos los jugadores han tocado el suelo
        if (!timerStarted.Value && AllPlayersGrounded())
            timerStarted.Value = true;

        if (!timerStarted.Value)
            return;

        // Calculamos el tiempo transcurrido
        elapsed += Time.deltaTime;

        int restante = Mathf.Max(0, raceSeconds - Mathf.CeilToInt(elapsed));
        if (restante != timeLeft.Value)
            timeLeft.Value = restante;

        // Comprobamos si se ha terminado el tiempo
        if (elapsed >= raceSeconds)
            StartCoroutine(FinishRoundRoutine());
    }

    private void UpdateTimerText()
    {
        if (timerText == null)
            return;

        // Mostramos un mensaje mientras esperamos a los jugadores
        if (!timerStarted.Value && timeLeft.Value == raceSeconds)
        {
            timerText.text = "Preparando...";
            return;
        }

        // Convertimos el tiempo a minutos y segundos
        int s = Mathf.Max(0, timeLeft.Value);
        timerText.text = $"{s / 60:00}:{s % 60:00}";
    }

    private bool AllPlayersGrounded()
    {
        // Comprobamos si existe el NetworkManager
        if (NetworkManager.Singleton == null)
            return false;

        // Indicamos las capas que usaremos para detectar el suelo
        int mask = groundMask.value == 0 ? ~0 : groundMask.value;
        int found = 0;

        // Recorremos los jugadores de la partida
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject po = client.PlayerObject;
            if (po == null)
                continue;

            found++;

            // Comprobamos si el jugador está tocando el suelo
            if (!Physics.Raycast(po.transform.position, Vector3.down, 1.1f, mask))
                return false;
        }

        // Comprobamos si todos los jugadores han aparecido
        return found > 0 && found >= totalPlayersAtStart;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si podemos registrar al jugador
        if (!IsServer || !IsSpawned || roundFinished)
            return;

        if (!other.CompareTag("Player"))
            return;

        // Buscamos el controlador del jugador
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        // Comprobamos si el jugador ya ha terminado
        ulong clientId = player.OwnerClientId;
        if (finishedClients.Contains(clientId))
            return;

        // Guardamos al jugador que ha terminado
        finishedClients.Add(clientId);

        // Calculamos su posición y los puntos que recibe
        int position = finishedClients.Count;
        int pts = GetPointsForPosition(position);

        // Añadimos los puntos al jugador
        player.AddPoints(pts);

        // Reproducimos el sonido de ganar para el jugador que llegó a meta
        PlayWinSoundClientRpc(clientId);

        // Teletransportamos al jugador a la zona de llegada
        TeleportToFinish(player);

        // Comprobamos si todos los jugadores han terminado
        if (totalPlayersAtStart > 0 && finishedClients.Count >= totalPlayersAtStart)
            StartCoroutine(FinishRoundRoutine());
    }

    private void TeleportToFinish(PlayerController player)
    {
        // Comprobamos si podemos teletransportar al jugador
        if (!IsServer || player == null || respawnFinish == null)
            return;

        // Guardamos la posición de llegada
        Vector3 targetPos = respawnFinish.position;

        // Buscamos el Rigidbody del jugador
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Detenemos el movimiento del jugador
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Actualizamos la posición del Rigidbody
            rb.position = targetPos;
        }

        // Colocamos al jugador en la posición de llegada
        player.transform.position = targetPos;
    }

    private int GetPointsForPosition(int position)
    {
        // Indicamos los puntos según la posición
        if (position == 1) return 8;
        if (position == 2) return 6;
        if (position == 3) return 4;
        return 2;
    }

    private void NotifyZeroPointsLosers()
    {
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.CompareTag("Player") && !finishedClients.Contains(client.ClientId))
            {
                PlayLoseSoundClientRpc(client.ClientId);
            }
        }
    }

    [ClientRpc]
    private void PlayWinSoundClientRpc(ulong winnerClientId)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId != winnerClientId)
            return;

        if (sonidoGanar != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoGanar);
            }
        }
    }

    [ClientRpc]
    private void PlayLoseSoundClientRpc(ulong loserClientId)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId != loserClientId)
            return;

        if (sonidoPerder != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoPerder);
            }
        }
    }

    private IEnumerator FinishRoundRoutine()
    {
        // Indicamos que la ronda ha terminado
        roundFinished = true;

        // Reproducimos el sonido a quienes no terminaron antes de que acabe el tiempo
        NotifyZeroPointsLosers();

        // Esperamos antes de cargar el siguiente minijuego
        yield return new WaitForSeconds(delayBeforeNextScene);

        // Cargamos un minijuego aleatorio
        if (nextMinigameLoader != null)
            nextMinigameLoader.LoadRandomMinigame();
    }
}
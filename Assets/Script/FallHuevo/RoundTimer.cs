using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class RoundTimer : NetworkBehaviour
{
    [Header("Duración")]
    public int roundSeconds = 180;

    [Header("Referencias")]
    public CountEgg basketTeam1;
    public CountEgg basketTeam2;
    public EggSpawner eggSpawner;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI resultText;

    [Header("Puntos")]
    public int winnerPoints = 4;
    public int loserPoints = 2;
    public float secondsBeforeNextScene = 2f;

    [Header("Sonidos")]
    public AudioClip sonidoVictoria;
    public AudioClip sonidoPerdida;

    [Header("Inicio del temporizador")]
    public LayerMask groundMask;

    public NetworkVariable<int> timeLeft = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<int> winningTeam = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> timerStarted = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float elapsed;
    private bool ending;
    private bool pointsAwarded;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Reiniciamos los valores al aparecer el objeto en la partida
        elapsed = 0f;
        ending = false;
        pointsAwarded = false;

        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Indicamos el tiempo inicial de la ronda
        timeLeft.Value = roundSeconds;
        winningTeam.Value = 0;

        // Esperamos a que todos los jugadores estén en el suelo
        timerStarted.Value = false;
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Detenemos las corrutinas cuando desaparece el objeto
        StopAllCoroutines();
        ending = true;
    }

    private void Update()
    {
        // Actualizamos el texto del temporizador
        if (timerText != null)
        {
            if (!timerStarted.Value && timeLeft.Value == roundSeconds)
            {
                timerText.text = "Preparando...";
            }
            else
            {
                int s = Mathf.Max(0, timeLeft.Value);
                timerText.text = $"{s / 60:00}:{s % 60:00}";
            }
        }

        // Comprobamos si somos el servidor y la ronda sigue activa
        if (IsServer && IsSpawned && !ending)
        {
            // Iniciamos el temporizador cuando todos los jugadores estén en el suelo
            if (!timerStarted.Value && AllPlayersGrounded())
            {
                timerStarted.Value = true;
            }

            // Comprobamos si el temporizador ya ha comenzado
            if (timerStarted.Value)
            {
                // Guardamos el tiempo transcurrido
                elapsed += Time.deltaTime;

                // Calculamos el tiempo restante de la ronda
                int restante = Mathf.Max(0, roundSeconds - Mathf.CeilToInt(elapsed));

                // Actualizamos el tiempo restante si ha cambiado
                if (restante != timeLeft.Value)
                {
                    timeLeft.Value = restante;
                }

                // Comprobamos si se ha terminado el tiempo
                if (elapsed >= roundSeconds)
                {
                    ending = true;
                    StartCoroutine(EndRound());
                }
            }
        }
    }

    private bool AllPlayersGrounded()
    {
        // Comprobamos si existe el administrador de red
        if (NetworkManager.Singleton == null)
        {
            return false;
        }

        // Guardamos las capas que utilizaremos para comprobar el suelo
        int mask = groundMask.value == 0 ? ~0 : groundMask.value;
        int found = 0;

        // Recorremos todos los jugadores conectados
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject po = client.PlayerObject;

            // Comprobamos si el jugador tiene un objeto asignado
            if (po == null)
            {
                continue;
            }

            found++;

            // Comprobamos si el jugador está tocando el suelo
            if (!Physics.Raycast(po.transform.position, Vector3.down, 1.1f, mask))
            {
                return false;
            }
        }

        // Comprobamos si se han encontrado jugadores y todos están en el suelo
        return found > 0;
    }

    private IEnumerator EndRound()
    {
        // Comprobamos si ya se han repartido los puntos
        if (pointsAwarded)
        {
            yield break;
        }

        // Indicamos que la ronda ha terminado
        pointsAwarded = true;
        ending = true;

        // Detenemos la aparición de huevos
        if (eggSpawner != null)
        {
            eggSpawner.StopSpawning();
        }

        // Guardamos los huevos que tiene cada equipo
        int s1 = (basketTeam1 != null) ? basketTeam1.eggsInBasket.Value : 0;
        int s2 = (basketTeam2 != null) ? basketTeam2.eggsInBasket.Value : 0;

        // Comprobamos qué equipo tiene más huevos
        int ganador = 0;
        if (s1 > s2)
        {
            ganador = 1;
        }
        else if (s2 > s1)
        {
            ganador = 2;
        }

        // Guardamos el equipo ganador
        winningTeam.Value = ganador;

        // Recorremos todos los jugadores conectados
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkObject po = client.PlayerObject;

            // Comprobamos si el jugador existe y tiene el tag correspondiente
            if (po == null || !po.CompareTag("Player"))
            {
                continue;
            }

            // Buscamos el controlador del jugador
            PlayerController pc = po.GetComponentInParent<PlayerController>();
            if (pc == null)
            {
                continue;
            }

            // Indicamos los puntos que recibirá el jugador
            bool won = ganador != 0 && pc.teamId.Value == ganador;
            int puntos = won ? winnerPoints : loserPoints;

            // Añadimos los puntos al jugador
            pc.AddPoints(puntos);

            // Reproducimos en el cliente correspondiente el sonido según gane (4 pts) o pierda (2 pts)
            PlayEndRoundSoundClientRpc(client.ClientId, won);
        }

        // Mostramos el resultado de la ronda a todos los jugadores
        ShowResultClientRpc(s1, s2, ganador);

        // Esperamos antes de cargar el siguiente minijuego
        yield return new WaitForSeconds(secondsBeforeNextScene);

        // Buscamos el cargador del siguiente minijuego
        NextMinigameLoader loader = FindFirstObjectByType<NextMinigameLoader>();
        if (loader != null)
        {
            loader.LoadRandomMinigame();
        }
    }

    [ClientRpc]
    private void PlayEndRoundSoundClientRpc(ulong targetClientId, bool won)
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.LocalClientId != targetClientId)
        {
            return;
        }

        AudioClip clip = won ? sonidoVictoria : sonidoPerdida;
        if (clip != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(clip);
            }
        }
    }

    [ClientRpc]
    private void ShowResultClientRpc(int s1, int s2, int ganador)
    {
        // Comprobamos si el objeto sigue apareciendo en la partida
        if (!IsSpawned)
        {
            return;
        }

        // Comprobamos si existe el texto del resultado
        if (resultText == null)
        {
            return;
        }

        // Mostramos el resultado de la ronda
        if (ganador == 0)
        {
            resultText.text = $"Empate {s1} - {s2}";
        }
        else
        {
            resultText.text = $"Gana Equipo {ganador} {s1} - {s2}";
        }
    }
}
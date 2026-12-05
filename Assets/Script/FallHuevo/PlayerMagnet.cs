using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMagnet : NetworkBehaviour
{
    [Header("Imán")]
    [SerializeField] private float magnetRadius = 5f;
    [SerializeField] private float pullSpeed = 8f;
    [SerializeField] private float pullDuration = 1.5f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private string requiredSceneName = "FallAtrapaHuevo";

    [Header("Objetivos")]
    [SerializeField] private LayerMask pullableLayers;
    [SerializeField] private string eggTag = "Egg";
    [SerializeField] private string playerTag = "Player";

    public NetworkVariable<bool> hasMagnet = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private bool isMagnetActive;
    private float magnetTimer;

    private bool IsSceneAllowed => SceneManager.GetActiveScene().name == requiredSceneName;
    private bool CanUseMagnet => IsSceneAllowed && hasMagnet.Value;

    private void Update()
    {
        if (!IsOwner || !CanUseMagnet) return;

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            ActivateMagnetServerRpc();
        }
    }

    [ServerRpc]
    private void ActivateMagnetServerRpc()
    {
        if (!IsServer || !CanUseMagnet) return;

        isMagnetActive = true;
        magnetTimer = pullDuration;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        if (!CanUseMagnet || !isMagnetActive)
        {
            isMagnetActive = false;
            return;
        }

        magnetTimer -= Time.fixedDeltaTime;
        if (magnetTimer <= 0f)
        {
            isMagnetActive = false;
            return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, magnetRadius, pullableLayers);
        foreach (Collider hit in hits)
        {
            // Ignorar cualquier collider de este mismo jugador.
            // No basta con comparar hit.gameObject: el modelo (SK_Cat) tiene
            // colliders propios en los huesos, y también hay que descartarlos.
            NetworkObject hitNetworkObject = hit.GetComponentInParent<NetworkObject>();
            if (hitNetworkObject != null && hitNetworkObject == NetworkObject)
            {
                continue;
            }

            if (!hit.CompareTag(eggTag) && !hit.CompareTag(playerTag)) continue;

            // No traer los objetos hasta dentro del cuerpo del jugador,
            // porque chocan con su cápsula y lo empujan.
            if (Vector3.Distance(transform.position, hit.transform.position) <= stopDistance)
            {
                continue;
            }

            Vector3 direction = (transform.position - hit.transform.position).normalized;
            Vector3 step = direction * pullSpeed * Time.fixedDeltaTime;

            Rigidbody rb = hit.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                rb.MovePosition(hit.transform.position + step);
            }
            else
            {
                hit.transform.position += step;
            }
        }
    }

    public static void AssignBalancedMagnets(List<PlayerController> players, string sceneName = "FallAtrapaHuevo")
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        if (SceneManager.GetActiveScene().name != sceneName) return;

        List<PlayerMagnet> team1Magnets = new List<PlayerMagnet>();
        List<PlayerMagnet> team2Magnets = new List<PlayerMagnet>();

        foreach (PlayerController player in players)
        {
            if (player == null) continue;

            PlayerMagnet magnet = player.GetComponent<PlayerMagnet>();
            if (magnet == null) continue;

            magnet.hasMagnet.Value = false;

            if (player.teamId.Value == 2)
            {
                team2Magnets.Add(magnet);
            }
            else
            {
                team1Magnets.Add(magnet);
            }
        }

        int totalPlayers = team1Magnets.Count + team2Magnets.Count;
        if (totalPlayers == 0) return;

        int n = Mathf.Max(0, Mathf.FloorToInt(totalPlayers / 2.5f - 2));
        int totalMagnets = Mathf.Min(totalPlayers, n + 2);

        int countTeam1 = Mathf.Min(team1Magnets.Count, totalMagnets / 2);
        int countTeam2 = Mathf.Min(team2Magnets.Count, totalMagnets - countTeam1);

        Shuffle(team1Magnets);
        Shuffle(team2Magnets);

        for (int i = 0; i < countTeam1; i++)
        {
            team1Magnets[i].hasMagnet.Value = true;
        }

        for (int i = 0; i < countTeam2; i++)
        {
            team2Magnets[i].hasMagnet.Value = true;
        }
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
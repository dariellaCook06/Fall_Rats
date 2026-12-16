using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class ZonePoint : NetworkBehaviour
{
    [Header("Destino y ronda")]
    public Transform targetPoint;
    public NextMinigameLoader nextMinigameLoader;
    public float delayBeforeNextScene = 2f;

    public AudioClip sonidoGanar;
    public AudioClip sonidoPerder;

    private readonly List<ulong> aliveClients = new List<ulong>();
    private bool roundFinished = false;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        roundFinished = false;
        aliveClients.Clear();

        if (!IsServer || NetworkManager.Singleton == null) return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.CompareTag("Player"))
            {
                aliveClients.Add(client.ClientId);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        StopAllCoroutines();
        aliveClients.Clear();
        roundFinished = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !IsSpawned || roundFinished) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.CompareTag("Player")) return;

        TeleportToTarget(player);

        ulong clientId = player.OwnerClientId;
        if (!aliveClients.Remove(clientId)) return;

        int survivorsLeft = aliveClients.Count;
        int place = survivorsLeft + 1;
        int pts = survivorsLeft == 0 ? 8 : GetPointsForPosition(place);

        player.AddPoints(pts);
        PlayerEliminatedClientRpc(clientId, place, pts);

        if (survivorsLeft == 1)
        {
            PlayLoseSoundClientRpc(clientId);
            GiveFirstPlace(aliveClients[0]);
            PlayWinSoundClientRpc();
            StartCoroutine(NextRoundRoutine());
        }
        else if (survivorsLeft == 0)
        {
            PlayWinSoundClientRpc();
            StartCoroutine(NextRoundRoutine());
        }
        else
        {
            PlayLoseSoundClientRpc(clientId);
        }
    }

    private void TeleportToTarget(PlayerController player)
    {
        if (targetPoint == null) return;

        Vector3 pos = targetPoint.position;
        Quaternion rot = targetPoint.rotation;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        NetworkTransform netTransform = player.GetComponent<NetworkTransform>();
        if (netTransform != null)
        {
            netTransform.Teleport(pos, rot, player.transform.localScale);
        }
        else
        {
            player.transform.SetPositionAndRotation(pos, rot);
            if (rb != null) rb.position = pos;
        }

        if (cc != null) cc.enabled = true;
    }

    private void GiveFirstPlace(ulong winnerId)
    {
        if (NetworkManager.Singleton == null) return;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(winnerId, out var client) &&
            client.PlayerObject != null)
        {
            PlayerController winner = client.PlayerObject.GetComponentInParent<PlayerController>();
            if (winner != null) winner.AddPoints(8);
        }
    }

    private int GetPointsForPosition(int position)
    {
        if (position == 1) return 8;
        if (position == 2) return 6;
        if (position == 3) return 4;
        return 2;
    }

    private IEnumerator NextRoundRoutine()
    {
        roundFinished = true;
        yield return new WaitForSeconds(delayBeforeNextScene);

        if (nextMinigameLoader == null) yield break;

        if (NextMinigameLoader.IsTieBreak())
            nextMinigameLoader.LoadRanking();
        else
            nextMinigameLoader.LoadRandomMinigame();
    }

    [ClientRpc]
    private void PlayWinSoundClientRpc()
    {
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

    [ClientRpc]
    private void PlayerEliminatedClientRpc(ulong clientId, int place, int pts)
    {
        Debug.Log($"Jugador {clientId} eliminado (puesto {place}, +{pts} pts)");
    }
}
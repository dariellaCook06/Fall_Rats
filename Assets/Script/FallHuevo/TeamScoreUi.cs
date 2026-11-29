using TMPro;
using Unity.Netcode;
using UnityEngine;

public class TeamScoreUi : NetworkBehaviour
{
    [Header("Cestas")]
    public CountEgg basketTeam1;
    public CountEgg basketTeam2;

    [Header("Textos")]
    public TextMeshProUGUI puntuacionPropiaPlayer;
    public TextMeshProUGUI puntuacionEnemiga;

    private PlayerController localPlayer;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (basketTeam1 != null)
            basketTeam1.eggsInBasket.OnValueChanged += OnScoreChanged;

        if (basketTeam2 != null)
            basketTeam2.eggsInBasket.OnValueChanged += OnScoreChanged;

        FindLocalPlayer();
        RefreshTexts();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        if (basketTeam1 != null)
            basketTeam1.eggsInBasket.OnValueChanged -= OnScoreChanged;

        if (basketTeam2 != null)
            basketTeam2.eggsInBasket.OnValueChanged -= OnScoreChanged;

        if (localPlayer != null)
            localPlayer.teamId.OnValueChanged -= OnTeamChanged;
    }

    private void FindLocalPlayer()
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.LocalClient == null)
            return;

        NetworkObject obj = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (obj == null)
            return;

        localPlayer = obj.GetComponentInParent<PlayerController>();
        if (localPlayer != null)
            localPlayer.teamId.OnValueChanged += OnTeamChanged;
    }

    private void OnScoreChanged(int anterior, int nuevo)
    {
        RefreshTexts();
    }

    private void OnTeamChanged(int anterior, int nuevo)
    {
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        int score1 = basketTeam1 != null ? basketTeam1.eggsInBasket.Value : 0;
        int score2 = basketTeam2 != null ? basketTeam2.eggsInBasket.Value : 0;

        int miEquipo = localPlayer != null ? localPlayer.teamId.Value : 1;

        if (puntuacionPropiaPlayer != null)
            puntuacionPropiaPlayer.text = (miEquipo == 1 ? score1 : score2).ToString();

        if (puntuacionEnemiga != null)
            puntuacionEnemiga.text = (miEquipo == 1 ? score2 : score1).ToString();
    }
}
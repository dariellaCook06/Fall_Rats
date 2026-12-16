using Unity.Netcode;
using UnityEngine;

public class PlayerAvatar : NetworkBehaviour
{
    public GameObject[] personajes;

    private NetworkVariable<int> personajeActual = new NetworkVariable<int>(0,NetworkVariableReadPermission.Everyone,NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        personajeActual.OnValueChanged += OnPersonajeCambiado;
        AplicarPersonaje(personajeActual.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        personajeActual.OnValueChanged -= OnPersonajeCambiado;
    }

    public void CambiarPersonaje(int index)
    {
        if (!IsOwner) return;
        if (personajes == null || index < 0 || index >= personajes.Length) return;

        CambiarPersonajeServerRpc(index);
    }

    [ServerRpc]
    private void CambiarPersonajeServerRpc(int index)
    {
        if (personajes == null || index < 0 || index >= personajes.Length) return;

        personajeActual.Value = index;
    }

    private void OnPersonajeCambiado(int anterior, int nuevo)
    {
        AplicarPersonaje(nuevo);
    }

    private void AplicarPersonaje(int index)
    {
        if (personajes == null) return;

        for (int i = 0; i < personajes.Length; i++)
        {
            if (personajes[i] != null)
                personajes[i].SetActive(i == index);
        }

        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
            controller.RefreshAnimator();

        SonicShout shout = GetComponent<SonicShout>();
        if (shout != null)
            shout.RefreshAnimator();
    }
}

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CountEgg : NetworkBehaviour
{
    [Header("Identificación de la cesta")]
    public string teamName = "Equipo 1";
    public string eggTag = "Egg";

    public NetworkVariable<int> eggsInBasket = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly List<ulong> eggsInsideIds = new List<ulong>();

    private void Awake()
    {
        // Buscamos el BoxCollider de la cesta
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            // Indicamos que el collider sea un trigger
            box.isTrigger = true;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Nos suscribimos al cambio de huevos en la cesta
        eggsInBasket.OnValueChanged += OnEggsChanged;

        // Comprobamos si somos el servidor
        if (IsServer)
        {
            // Reiniciamos la lista y el contador de huevos
            eggsInsideIds.Clear();
            eggsInBasket.Value = 0;
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        // Dejamos de escuchar los cambios de huevos
        eggsInBasket.OnValueChanged -= OnEggsChanged;

        // Comprobamos si somos el servidor
        if (IsServer)
        {
            // Limpiamos la lista de huevos
            eggsInsideIds.Clear();
        }
    }

    private void OnEggsChanged(int previousValue, int newValue)
    {
        // Mostramos la cantidad de huevos que hay en la cesta
        Debug.Log($"[{teamName}] Huevos en canasta: {newValue}");
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos el NetworkObject del huevo
        NetworkObject eggNetObj = other.GetComponentInParent<NetworkObject>();
        if (eggNetObj == null || !eggNetObj.CompareTag(eggTag))
        {
            return;
        }

        // Comprobamos si el huevo todavía no está en la lista
        if (!eggsInsideIds.Contains(eggNetObj.NetworkObjectId))
        {
            // Añadimos el huevo y actualizamos el contador
            eggsInsideIds.Add(eggNetObj.NetworkObjectId);
            eggsInBasket.Value = eggsInsideIds.Count;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Comprobamos si somos el servidor
        if (!IsServer)
        {
            return;
        }

        // Buscamos el NetworkObject del huevo
        NetworkObject eggNetObj = other.GetComponentInParent<NetworkObject>();
        if (eggNetObj == null || !eggNetObj.CompareTag(eggTag))
        {
            return;
        }

        // Comprobamos si el huevo estaba en la lista
        if (eggsInsideIds.Remove(eggNetObj.NetworkObjectId))
        {
            // Actualizamos el contador de huevos
            eggsInBasket.Value = eggsInsideIds.Count;
        }
    }
}

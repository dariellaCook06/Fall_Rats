using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ZonaPulsaT : MonoBehaviour
{
    public GameObject promptCanvas;
    public Canvas startCanvas;
    public StartScript startScript;

    private bool canInteract;
    private bool isOpen;

    private void Start()
    {
        if (startScript == null && startCanvas != null)
            startScript = startCanvas.GetComponent<StartScript>();

        if (startScript == null)
            startScript = FindFirstObjectByType<StartScript>();

        if (promptCanvas != null)
            promptCanvas.SetActive(false);

        CloseStartUI();
    }

    private void LateUpdate()
    {
        Transform jugador = PlayerCamera.LocalTarget;

        if (promptCanvas != null && promptCanvas.activeSelf && jugador != null)
        {
            Vector3 punto = jugador.position + Vector3.up * 1.5f;

            promptCanvas.transform.LookAt(2f * promptCanvas.transform.position - punto);
        }
    }

    private void Update()
    {
        if (!canInteract || Keyboard.current == null) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            if (isOpen)
                CloseStartUI();
            else
                OpenStartUI();
        }
    }

    private void OpenStartUI()
    {
        isOpen = true;

        PlayerCamera.SetCursorVisible(true);

        if (promptCanvas != null)
            promptCanvas.SetActive(false);

        if (startScript != null)
            startScript.ShowStartCanvas();
        else if (startCanvas != null)
            startCanvas.enabled = true;
    }

    private void CloseStartUI()
    {
        isOpen = false;

        PlayerCamera.SetCursorVisible(false);

        if (startScript != null)
            startScript.HideStartCanvas();
        else if (startCanvas != null)
            startCanvas.enabled = false;
    }

    /// <summary>Lo llama el botón Exit del canvas para que T vuelva a funcionar.</summary>
    public void ForceClose()
    {
        CloseStartUI();

        if (canInteract && promptCanvas != null)
            promptCanvas.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        var netObj = other.GetComponentInParent<NetworkObject>();
        if (netObj == null || !netObj.IsPlayerObject || !netObj.IsOwner) return;

        canInteract = true;

        if (!isOpen && promptCanvas != null)
            promptCanvas.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        var netObj = other.GetComponentInParent<NetworkObject>();
        if (netObj == null || !netObj.IsPlayerObject || !netObj.IsOwner) return;

        canInteract = false;

        if (promptCanvas != null)
            promptCanvas.SetActive(false);

        CloseStartUI();
    }
}
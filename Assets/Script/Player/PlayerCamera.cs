using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerCamera : NetworkBehaviour
{
    [Header("Referencias")]
    public Transform target;
    public Camera cam;
    public AudioListener audioListener;

    [Header("Distancia y altura")]
    public Vector3 lookOffset = new Vector3(0f, 1.5f, 0f);
    public float distance = 6f;
    public float minDistance = 1.2f;
    public float followSmoothness = 12f;

    [Header("Rotación")]
    public float sensitivityX = 2.5f;
    public float sensitivityY = 2f;
    public float minPitch = -20f;
    public float maxPitch = 65f;
    public bool lockCursor = true;

    [Header("Evitar atravesar paredes")]
    public LayerMask obstacleMask;
    public float sphereRadius = 0.35f;

    private float yaw = 0f;
    private float pitch = 15f;
    private Vector3 currentDesiredPos;

    private static PlayerCamera localInstance;
    private bool cursorFree;

    // Guardamos el jugador local. Así el cartel "Pulsa T" puede mirar siempre al jugador
    // y no a una cámara estática de la escena que también tenga el tag MainCamera.
    public static Transform LocalTarget { get; private set; }

    public static void SetCursorVisible(bool visible)
    {
        if (localInstance == null)
        {
            return;
        }

        localInstance.cursorFree = visible;

        bool showCursor = visible || !localInstance.lockCursor;
        Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = showCursor;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsOwner)
        {
            if (cam != null)
            {
                cam.enabled = false;
            }

            if (audioListener != null)
            {
                audioListener.enabled = false;
            }

            enabled = false;
            return;
        }

        if (cam != null)
        {
            cam.enabled = true;
        }

        if (audioListener != null)
        {
            audioListener.enabled = true;
        }

        if (target == null)
        {
            target = transform.root;
        }

        // Guardamos al jugador para que el cartel se oriente hacia él
        LocalTarget = target;

        yaw = target.eulerAngles.y;
        currentDesiredPos = transform.position;

        localInstance = this;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        SetCursorVisible(false);
    }

    public override void OnNetworkDespawn()
    {
        if (localInstance == this)
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            localInstance = null;

            // Limpiamos la referencia para no mirar a un jugador viejo tras cambiar de escena
            if (LocalTarget == target)
            {
                LocalTarget = null;
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        base.OnNetworkDespawn();
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        if (newScene.name == "ShowRanking")
        {
            SetCursorVisible(true);
        }
        else if (newScene.name != "Lobby")
        {
            SetCursorVisible(false);
        }
    }

    private void Update()
    {
        if (!IsOwner)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame)
        {
            SetCursorVisible(!cursorFree);
        }
    }

    private void LateUpdate()
    {
        if (!IsOwner)
        {
            return;
        }

        if (target == null)
        {
            return;
        }

        Vector2 lookDelta = Vector2.zero;

        if (!cursorFree)
        {
            if (Mouse.current != null)
            {
                lookDelta += Mouse.current.delta.ReadValue();
            }

            if (Gamepad.current != null)
            {
                lookDelta += Gamepad.current.rightStick.ReadValue() * 10f;
            }
        }

        float mouseX = lookDelta.x * sensitivityX * 0.02f;
        float mouseY = lookDelta.y * sensitivityY * 0.02f;

        yaw += mouseX;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivotPos = target.position + lookOffset;
        Vector3 desiredDirection = rotation * Vector3.back;

        float finalDistance = distance;

        if (Physics.SphereCast(pivotPos, sphereRadius, desiredDirection, out RaycastHit hit, distance, obstacleMask))
        {
            finalDistance = Mathf.Clamp(hit.distance - 0.1f, minDistance, distance);
        }

        Vector3 targetPosition = pivotPos + desiredDirection * finalDistance;
        currentDesiredPos = Vector3.Lerp(currentDesiredPos, targetPosition, followSmoothness * Time.deltaTime);

        transform.position = currentDesiredPos;
        transform.LookAt(pivotPos);
    }
}
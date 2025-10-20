using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

/// <summary>
/// Manages player camera and body rotation with network synchronization.
/// Handles mouse look input and syncs body rotation across clients.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerLookController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Settings")]
    [SerializeField] private float lookSensitivity = 100f;
    
    public bool IsLookOverridden { get; set; } = false;

    private PlayerInput playerInput;
    private InputAction lookAction;
    private float xRotation = 0f;
    
    private NetworkVariable<float> networkBodyYaw = new NetworkVariable<float>(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            playerInput = GetComponent<PlayerInput>();
            lookAction = playerInput.actions.FindAction("Look");

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            networkBodyYaw.OnValueChanged += OnBodyYawChanged;
        }
    }
    
    public override void OnNetworkDespawn()
    {
        if (!IsOwner)
        {
            networkBodyYaw.OnValueChanged -= OnBodyYawChanged;
        }
    }
    
    /// <summary>
    /// Applies networked body rotation for non-owner clients.
    /// </summary>
    private void OnBodyYawChanged(float previousValue, float newValue)
    {
        if (!IsOwner)
        {
            transform.rotation = Quaternion.Euler(0, newValue, 0);
        }
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Handles mouse look input and updates camera/body rotation.
    /// </summary>
    void Update()
    {
        if (!IsOwner || IsLookOverridden) return;

        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        
        float mouseX = lookInput.x * lookSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * lookSensitivity * Time.deltaTime;

        float newYaw = transform.eulerAngles.y + mouseX;
        transform.rotation = Quaternion.Euler(0, newYaw, 0);
        networkBodyYaw.Value = newYaw;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        
        UpdateAimDirectionServerRpc(cameraTransform.rotation);
    }
    
    /// <summary>
    /// Sends aim direction data to server for logging and analysis.
    /// </summary>
    [ServerRpc]
    private void UpdateAimDirectionServerRpc(Quaternion cameraRotation)
    {
        if (!IsServer) return;
        
        Vector3 eulerAngles = cameraRotation.eulerAngles;
        Vector3 playerPosition = transform.position;
        
        var aimEvent = new PlayerAimUpdateEvent
        {
            PlayerId = NetworkObjectId,
            Yaw = eulerAngles.y,
            Pitch = eulerAngles.x,
            PositionX = playerPosition.x,
            PositionY = playerPosition.y,
            PositionZ = playerPosition.z
        };
        
        LoggingService.Instance.LogPlayerAimUpdate(aimEvent);
    }
}

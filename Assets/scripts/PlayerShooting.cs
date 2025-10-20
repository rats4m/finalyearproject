using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles weapon firing with server-side validation and lag compensation.
/// Performs authoritative hit detection and manages shot visualization.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerShooting : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject tracerPrefab;

    [Header("Settings")]
    [SerializeField] private float fireRange = 100f;
    [SerializeField] private float maxShotOriginDiscrepancy = 2.0f;

    private PlayerInput playerInput;
    private InputAction fireAction;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            this.enabled = false;
            return;
        }

        playerInput = GetComponent<PlayerInput>();
        fireAction = playerInput.actions.FindAction("Fire");

        if (fireAction == null)
        {
            Debug.LogError("PlayerShooting: Could not find a 'Fire' action. Check your Input Action Asset.", this);
            this.enabled = false;
        }
    }

    /// <summary>
    /// Checks for fire input and sends shot request to server.
    /// </summary>
    void Update()
    {
        if (fireAction != null && fireAction.triggered)
        {
            FireServerRpc((float)NetworkManager.Singleton.LocalTime.Time, transform.position, playerCamera.transform.forward);
        }
    }

    /// <summary>
    /// Processes shot request with lag compensation and validation.
    /// </summary>
    [ServerRpc]
    private void FireServerRpc(float clientTimestamp, Vector3 clientPosition, Vector3 clientLookDirection, ServerRpcParams rpcParams = default)
    {
        ulong shooterId = rpcParams.Receive.SenderClientId;
        
        if (!ValidateShotOrigin(shooterId, clientPosition)) return;
        
        try
        {
            LagCompensationManager.Instance.RewindToTimestamp(clientTimestamp, shooterId);
            ProcessShot(shooterId, clientPosition, clientLookDirection);
        }
        finally
        {
            LagCompensationManager.Instance.RestorePlayerPositions();
        }
    }
    
    /// <summary>
    /// Validates shot origin position against server position.
    /// </summary>
    private bool ValidateShotOrigin(ulong shooterId, Vector3 clientPosition)
    {
        NetworkObject shooterNetworkObject = NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(shooterId);
        if (shooterNetworkObject != null)
        {
            Vector3 serverPosition = shooterNetworkObject.transform.position;
            float discrepancy = Vector3.Distance(serverPosition, clientPosition);
            
            if (discrepancy > maxShotOriginDiscrepancy)
            {
                Debug.LogWarning($"Shot rejected: Player {shooterId} position discrepancy {discrepancy:F3}m (max: {maxShotOriginDiscrepancy:F3}m)");
                return false;
            }
        }
        return true;
    }
    
    /// <summary>
    /// Performs raycast and handles hit detection.
    /// </summary>
    private void ProcessShot(ulong shooterId, Vector3 clientPosition, Vector3 clientLookDirection)
    {
        Vector3 rayStart = clientPosition + clientLookDirection.normalized * 0.1f;
        Ray ray = new Ray(rayStart, clientLookDirection.normalized);
        RaycastHit hitInfo;
        Vector3 endPoint = ray.GetPoint(fireRange);
        
        bool hit = false;
        ulong? hitPlayerId = null;
        
        if (Physics.Raycast(ray, out hitInfo, fireRange))
        {
            endPoint = hitInfo.point;
            
            if (hitInfo.collider.TryGetComponent<PlayerHealth>(out var playerHealth))
            {
                hit = true;
                hitPlayerId = playerHealth.NetworkObjectId;
                playerHealth.TakeDamage(25, shooterId, hitInfo.point);
            }
        }
        
        LogShotEvent(shooterId, ray, hit, hitPlayerId, endPoint);
        ShowShotVisualClientRpc(ray.origin, endPoint);
    }
    
    /// <summary>
    /// Logs shot event to database.
    /// </summary>
    private void LogShotEvent(ulong shooterId, Ray ray, bool hit, ulong? hitPlayerId, Vector3 endPoint)
    {
        var shotEvent = new ShotEvent
        {
            ShooterId = shooterId,
            OriginX = ray.origin.x,
            OriginY = ray.origin.y,
            OriginZ = ray.origin.z,
            DirectionX = ray.direction.x,
            DirectionY = ray.direction.y,
            DirectionZ = ray.direction.z,
            Hit = hit,
            HitPlayerId = hitPlayerId,
            HitX = hit ? endPoint.x : (float?)null,
            HitY = hit ? endPoint.y : (float?)null,
            HitZ = hit ? endPoint.z : (float?)null
        };
        
        LoggingService.Instance.LogShotFired(shotEvent);
    }

    /// <summary>
    /// Displays shot tracer visual effect on all clients.
    /// </summary>
    [ClientRpc]
    private void ShowShotVisualClientRpc(Vector3 startPoint, Vector3 endPoint)
    {
        if (tracerPrefab != null)
        {
            GameObject tracer = Instantiate(tracerPrefab, startPoint, Quaternion.identity);
            LineRenderer lr = tracer.GetComponent<LineRenderer>();

            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.SetPosition(0, startPoint);
            lr.SetPosition(1, endPoint);
        }
    }
}

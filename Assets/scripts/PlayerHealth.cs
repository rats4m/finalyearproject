using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Manages player health, damage processing, and respawning.
/// Integrates with logging and visibility systems.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : NetworkBehaviour
{
    [Header("Settings")]
    [SerializeField] private int maxHealth = 100;
    private CharacterController controller;

    public NetworkVariable<int> CurrentHealth = new NetworkVariable<int>(
        default,
        NetworkVariableReadPermission.Everyone, 
        NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            CurrentHealth.Value = maxHealth;
            LagCompensationManager.Instance.TrackPlayer(NetworkObjectId, transform);
            VisibilityManager.Instance.TrackPlayer(NetworkObject);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            LagCompensationManager.Instance.StopTrackingPlayer(NetworkObjectId);
            VisibilityManager.Instance.StopTrackingPlayer(NetworkObject);
        }
    }

    /// <summary>
    /// Processes damage and logs the event. Triggers respawn if fatal.
    /// </summary>
    public void TakeDamage(int damageAmount, ulong attackerId, Vector3 hitPosition)
    {
        if (!IsServer) return;

        int healthBefore = CurrentHealth.Value;
        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damageAmount, 0);
        int healthAfter = CurrentHealth.Value;
        
        LogDamageEvent(attackerId, damageAmount, healthBefore, healthAfter, hitPosition);

        if (CurrentHealth.Value <= 0)
        {
            Respawn();
        }
    }
    
    /// <summary>
    /// Creates and logs damage event data.
    /// </summary>
    private void LogDamageEvent(ulong attackerId, int damageAmount, int healthBefore, int healthAfter, Vector3 hitPosition)
    {
        var damageEvent = new PlayerDamagedEvent
        {
            VictimId = NetworkObjectId,
            AttackerId = attackerId,
            DamageAmount = damageAmount,
            VictimHealthBefore = healthBefore,
            VictimHealthAfter = healthAfter,
            HitPositionX = hitPosition.x,
            HitPositionY = hitPosition.y,
            HitPositionZ = hitPosition.z,
            WasFatal = healthAfter <= 0
        };
        
        LoggingService.Instance.LogPlayerDamaged(damageEvent);
    }

    /// <summary>
    /// Respawns player at a random spawn point and resets health.
    /// </summary>
    private void Respawn()
    {
        Vector3 spawnPoint = GetSpawnPoint();
        TeleportToPosition(spawnPoint);
        CurrentHealth.Value = maxHealth;
        
        Debug.Log($"Player {NetworkObjectId} respawned at {spawnPoint}");
    }
    
    /// <summary>
    /// Gets a spawn point from SpawnManager or uses fallback.
    /// </summary>
    private Vector3 GetSpawnPoint()
    {
        if (SpawnManager.Instance != null)
        {
            return SpawnManager.Instance.GetRandomSpawnPoint();
        }
        
        Debug.LogWarning("SpawnManager.Instance is null! Using fallback random spawn.");
        return new Vector3(Random.Range(-20f, 20f), 1f, Random.Range(-20f, 20f));
    }
    
    /// <summary>
    /// Safely teleports player to specified position.
    /// </summary>
    private void TeleportToPosition(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }
}

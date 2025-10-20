using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Provides server-side lag compensation by maintaining player position history.
/// Allows rewinding player positions to validate shots at specific timestamps.
/// </summary>
public class LagCompensationManager : NetworkBehaviour
{
    public static LagCompensationManager Instance { get; private set; }
    
    [Header("Settings")]
    [SerializeField] private float historyDuration = 1.0f;
    [SerializeField] private float tickRate = 60f;
    
    /// <summary>
    /// Represents a player's position and rotation at a specific time.
    /// </summary>
    private class PlayerSnapshot
    {
        public Vector3 position;
        public Quaternion rotation;
        public float timestamp;
    }
    
    /// <summary>
    /// Maintains historical snapshots for a specific player.
    /// </summary>
    private class PlayerHistory
    {
        public Transform playerTransform;
        public Queue<PlayerSnapshot> snapshots = new Queue<PlayerSnapshot>();
    }
    
    private Dictionary<ulong, PlayerHistory> trackedPlayers = new Dictionary<ulong, PlayerHistory>();
    private Dictionary<ulong, PlayerSnapshot> originalStates = new Dictionary<ulong, PlayerSnapshot>();
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            enabled = false;
            return;
        }
        
        InvokeRepeating(nameof(CaptureSnapshots), 0f, 1f / tickRate);
    }
    
    public void TrackPlayer(ulong networkObjectId, Transform playerTransform)
    {
        if (!IsServer) return;
        
        if (!trackedPlayers.ContainsKey(networkObjectId))
        {
            trackedPlayers[networkObjectId] = new PlayerHistory
            {
                playerTransform = playerTransform
            };
        }
    }
    
    public void StopTrackingPlayer(ulong networkObjectId)
    {
        if (!IsServer) return;
        
        trackedPlayers.Remove(networkObjectId);
        originalStates.Remove(networkObjectId);
    }
    
    private void CaptureSnapshots()
    {
        if (!IsServer) return;
        
        float currentTime = (float)NetworkManager.ServerTime.Time;
        
        foreach (var kvp in trackedPlayers)
        {
            var playerHistory = kvp.Value;
            if (playerHistory.playerTransform == null) continue;
            
            var snapshot = new PlayerSnapshot
            {
                position = playerHistory.playerTransform.position,
                rotation = playerHistory.playerTransform.rotation,
                timestamp = currentTime
            };
            
            playerHistory.snapshots.Enqueue(snapshot);
            
            // Remove old snapshots
            while (playerHistory.snapshots.Count > 0 && 
                   currentTime - playerHistory.snapshots.Peek().timestamp > historyDuration)
            {
                playerHistory.snapshots.Dequeue();
            }
        }
    }
    
    /// <summary>
    /// Rewinds all tracked players (except shooter) to positions at the specified timestamp.
    /// </summary>
    public void RewindToTimestamp(float timestamp, ulong shooterId)
    {
        if (!IsServer) return;
        
        originalStates.Clear();
        
        foreach (var kvp in trackedPlayers)
        {
            ulong playerId = kvp.Key;
            var playerHistory = kvp.Value;
            
            if (playerHistory.playerTransform == null || playerId == shooterId) continue;
            
            StoreOriginalState(playerId, playerHistory);
            ApplyHistoricalSnapshot(playerHistory, timestamp);
        }
    }
    
    /// <summary>
    /// Stores the current state of a player before rewinding.
    /// </summary>
    private void StoreOriginalState(ulong playerId, PlayerHistory playerHistory)
    {
        originalStates[playerId] = new PlayerSnapshot
        {
            position = playerHistory.playerTransform.position,
            rotation = playerHistory.playerTransform.rotation,
            timestamp = (float)NetworkManager.Singleton.ServerTime.Time
        };
    }
    
    /// <summary>
    /// Applies the best historical snapshot for the given timestamp.
    /// </summary>
    private void ApplyHistoricalSnapshot(PlayerHistory playerHistory, float timestamp)
    {
        PlayerSnapshot bestSnapshot = FindSnapshotForTimestamp(playerHistory, timestamp);
        if (bestSnapshot != null)
        {
            playerHistory.playerTransform.position = bestSnapshot.position;
            playerHistory.playerTransform.rotation = bestSnapshot.rotation;
        }
    }
    
    /// <summary>
    /// Restores all players to their pre-rewind positions.
    /// </summary>
    public void RestorePlayerPositions()
    {
        if (!IsServer) return;
        
        foreach (var kvp in originalStates)
        {
            ulong playerId = kvp.Key;
            var originalState = kvp.Value;
            
            if (trackedPlayers.ContainsKey(playerId) && 
                trackedPlayers[playerId].playerTransform != null)
            {
                trackedPlayers[playerId].playerTransform.position = originalState.position;
                trackedPlayers[playerId].playerTransform.rotation = originalState.rotation;
            }
        }
        
        originalStates.Clear();
    }
    
    /// <summary>
    /// Finds the snapshot closest to the specified timestamp.
    /// </summary>
    private PlayerSnapshot FindSnapshotForTimestamp(PlayerHistory playerHistory, float timestamp)
    {
        PlayerSnapshot bestSnapshot = null;
        float bestTimeDiff = float.MaxValue;
        
        foreach (var snapshot in playerHistory.snapshots)
        {
            float timeDiff = Mathf.Abs(snapshot.timestamp - timestamp);
            if (timeDiff < bestTimeDiff)
            {
                bestTimeDiff = timeDiff;
                bestSnapshot = snapshot;
            }
        }
        
        return bestSnapshot;
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
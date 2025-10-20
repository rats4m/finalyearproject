using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Manages server-side player visibility culling to prevent wallhack cheats.
/// Tracks line-of-sight between players and manages network object visibility.
/// </summary>
public class VisibilityManager
{
    public static VisibilityManager Instance { get; private set; } = new VisibilityManager();
    
    private Dictionary<ulong, NetworkObject> trackedPlayers = new Dictionary<ulong, NetworkObject>();
    private Dictionary<ulong, HashSet<ulong>> playerVisibilityMap = new Dictionary<ulong, HashSet<ulong>>();
    
    public void TrackPlayer(NetworkObject playerNetworkObject)
    {
        if (playerNetworkObject == null) return;
        
        ulong playerId = playerNetworkObject.NetworkObjectId;
        trackedPlayers[playerId] = playerNetworkObject;
        
        if (!playerVisibilityMap.ContainsKey(playerId))
        {
            playerVisibilityMap[playerId] = new HashSet<ulong>();
        }
        
        Debug.Log($"VisibilityManager: Now tracking player {playerId}");
    }
    
    public void StopTrackingPlayer(NetworkObject playerNetworkObject)
    {
        if (playerNetworkObject == null) return;
        
        ulong playerId = playerNetworkObject.NetworkObjectId;
        trackedPlayers.Remove(playerId);
        playerVisibilityMap.Remove(playerId);
        
        // Remove this player from other players' visibility sets
        foreach (var visSet in playerVisibilityMap.Values)
        {
            visSet.Remove(playerId);
        }
        
        Debug.Log($"VisibilityManager: Stopped tracking player {playerId}");
    }
    
    /// <summary>
    /// Updates visibility for all tracked players based on line-of-sight calculations.
    /// </summary>
    public void UpdateAllPlayerVisibility()
    {
        if (VisibilityConfig.Instance == null) return;
        
        var playerList = new List<ulong>(trackedPlayers.Keys);
        
        foreach (ulong observerId in playerList)
        {
            if (!trackedPlayers.TryGetValue(observerId, out NetworkObject observer) || observer == null)
                continue;
                
            UpdatePlayerVisibility(observerId, observer);
        }
    }
    
    /// <summary>
    /// Updates visibility for a specific observer player.
    /// </summary>
    private void UpdatePlayerVisibility(ulong observerId, NetworkObject observer)
    {
        var config = VisibilityConfig.Instance;
        var currentlyVisible = CalculateVisiblePlayers(observer, observerId, config);
        
        if (!playerVisibilityMap.ContainsKey(observerId))
        {
            playerVisibilityMap[observerId] = new HashSet<ulong>();
        }
        
        var previouslyVisible = playerVisibilityMap[observerId];
        ApplyVisibilityChanges(observerId, currentlyVisible, previouslyVisible);
        playerVisibilityMap[observerId] = currentlyVisible;
    }
    
    /// <summary>
    /// Calculates which players are visible to the observer.
    /// </summary>
    private HashSet<ulong> CalculateVisiblePlayers(NetworkObject observer, ulong observerId, VisibilityConfig config)
    {
        var currentlyVisible = new HashSet<ulong>();
        Vector3 observerPos = observer.transform.position;
        observerPos.y += 1.6f;
        
        foreach (var kvp in trackedPlayers)
        {
            ulong targetId = kvp.Key;
            NetworkObject target = kvp.Value;
            
            if (targetId == observerId || target == null) continue;
            
            if (IsPlayerVisible(observerPos, target, config))
            {
                currentlyVisible.Add(targetId);
            }
        }
        
        return currentlyVisible;
    }
    
    /// <summary>
    /// Checks if a target player is visible from observer position.
    /// </summary>
    private bool IsPlayerVisible(Vector3 observerPos, NetworkObject target, VisibilityConfig config)
    {
        Vector3 targetPos = target.transform.position;
        targetPos.y += 1.6f;
        
        float distance = Vector3.Distance(observerPos, targetPos);
        if (distance > config.MaxVisibilityDistance) return false;
        
        Vector3 direction = (targetPos - observerPos).normalized;
        Vector3 rayStart = observerPos + direction * config.RaycastOffset;
        
        return !Physics.Raycast(rayStart, direction, distance - config.RaycastOffset, config.OcclusionLayers);
    }
    
    /// <summary>
    /// Applies visibility changes between current and previous visibility states.
    /// </summary>
    private void ApplyVisibilityChanges(ulong observerId, HashSet<ulong> currentlyVisible, HashSet<ulong> previouslyVisible)
    {
        var newlyVisible = new HashSet<ulong>(currentlyVisible);
        newlyVisible.ExceptWith(previouslyVisible);
        
        var newlyHidden = new HashSet<ulong>(previouslyVisible);
        newlyHidden.ExceptWith(currentlyVisible);
        
        foreach (ulong playerId in newlyVisible)
        {
            SetPlayerVisibility(observerId, playerId, true);
        }
        
        foreach (ulong playerId in newlyHidden)
        {
            SetPlayerVisibility(observerId, playerId, false);
        }
    }
    
    /// <summary>
    /// Sets visibility state between observer and target players.
    /// Currently logs changes - production implementation would handle network culling.
    /// </summary>
    private void SetPlayerVisibility(ulong observerId, ulong targetId, bool visible)
    {
        if (!trackedPlayers.TryGetValue(observerId, out NetworkObject observer) || observer == null) return;
        if (!trackedPlayers.TryGetValue(targetId, out NetworkObject target) || target == null) return;
        
        Debug.Log($"[Visibility] Player {targetId} is now {(visible ? "visible" : "hidden")} to player {observerId}");
        
        // TODO: Implement actual network culling for production
    }
    
    public bool IsPlayerVisibleTo(ulong observerId, ulong targetId)
    {
        if (!playerVisibilityMap.TryGetValue(observerId, out HashSet<ulong> visiblePlayers))
        {
            return false;
        }
        
        return visiblePlayers.Contains(targetId);
    }
}
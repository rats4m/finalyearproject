using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Analyzes player behavior patterns to detect potential cheating.
/// Tracks aim patterns, movement anomalies, and maintains suspicion scores.
/// </summary>
public class HeuristicsEngine : NetworkBehaviour
{
    public static HeuristicsEngine Instance { get; private set; }
    
    [Header("Detection Settings")]
    [SerializeField] private float aimSuspicionThreshold = 0.95f; // Suspiciously high accuracy
    [SerializeField] private float rapidAimChangeThreshold = 1800f; // Much higher threshold - 1800°/s
    [SerializeField] private int aimUpdateWindow = 60; // Number of recent updates to analyze
    [SerializeField] private int suspicionDecayRate = 1; // Points to decay per minute
    [SerializeField] private float suspicionDecayInterval = 30f; // Decay every 30 seconds
    
    private Dictionary<ulong, List<PlayerAimUpdateEvent>> playerAimHistory = new Dictionary<ulong, List<PlayerAimUpdateEvent>>();
    private Dictionary<ulong, int> playerSuspicionScores = new Dictionary<ulong, int>();
    private Dictionary<ulong, float> lastSuspicionDecay = new Dictionary<ulong, float>();
    private Dictionary<ulong, int> rapidAimConsecutiveCount = new Dictionary<ulong, int>();
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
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
        
        Debug.Log("HeuristicsEngine initialized on server");
    }
    
    /// <summary>
    /// Analyzes aim update for suspicious patterns and updates player tracking data.
    /// </summary>
    public void AnalyzeAimUpdate(PlayerAimUpdateEvent aimEvent)
    {
        if (!IsServer) return;
        
        ulong playerId = aimEvent.PlayerId;
        InitializePlayerTracking(playerId, aimEvent.Timestamp);
        ApplySuspicionDecay(playerId, aimEvent.Timestamp);
        
        var aimHistory = playerAimHistory[playerId];
        aimHistory.Add(aimEvent);
        
        if (aimHistory.Count > aimUpdateWindow)
        {
            aimHistory.RemoveAt(0);
        }
        
        AnalyzeRapidAimChanges(playerId, aimHistory);
        AnalyzePerfectTracking(playerId, aimHistory);
    }
    
    /// <summary>
    /// Initializes tracking data for new players.
    /// </summary>
    private void InitializePlayerTracking(ulong playerId, float timestamp)
    {
        if (!playerAimHistory.ContainsKey(playerId))
        {
            playerAimHistory[playerId] = new List<PlayerAimUpdateEvent>();
            playerSuspicionScores[playerId] = 0;
            lastSuspicionDecay[playerId] = timestamp;
            rapidAimConsecutiveCount[playerId] = 0;
        }
    }
    
    /// <summary>
    /// Analyzes aim changes for unnaturally rapid movement patterns.
    /// </summary>
    private void AnalyzeRapidAimChanges(ulong playerId, List<PlayerAimUpdateEvent> aimHistory)
    {
        if (aimHistory.Count < 2) return;
        
        var latest = aimHistory[aimHistory.Count - 1];
        var previous = aimHistory[aimHistory.Count - 2];
        
        float timeDelta = latest.Timestamp - previous.Timestamp;
        if (timeDelta <= 0.001f) return;
        
        float angularVelocity = CalculateAngularVelocity(previous, latest, timeDelta);
        ProcessRapidAimDetection(playerId, angularVelocity);
    }
    
    /// <summary>
    /// Calculates angular velocity between two aim states.
    /// </summary>
    private float CalculateAngularVelocity(PlayerAimUpdateEvent previous, PlayerAimUpdateEvent latest, float timeDelta)
    {
        float yawChange = Mathf.DeltaAngle(previous.Yaw, latest.Yaw);
        float pitchChange = Mathf.DeltaAngle(previous.Pitch, latest.Pitch);
        float totalAngularChange = Mathf.Sqrt(yawChange * yawChange + pitchChange * pitchChange);
        return totalAngularChange / timeDelta;
    }
    
    /// <summary>
    /// Processes rapid aim detection logic and updates suspicion.
    /// </summary>
    private void ProcessRapidAimDetection(ulong playerId, float angularVelocity)
    {
        if (angularVelocity > rapidAimChangeThreshold)
        {
            rapidAimConsecutiveCount[playerId]++;
            
            if (rapidAimConsecutiveCount[playerId] >= 5)
            {
                IncreaseSuspicion(playerId, 1, $"Sustained rapid aim changes: {angularVelocity:F0}°/s");
                rapidAimConsecutiveCount[playerId] = 0;
            }
        }
        else if (angularVelocity < rapidAimChangeThreshold * 0.5f)
        {
            rapidAimConsecutiveCount[playerId] = 0;
        }
    }
    
    /// <summary>
    /// Analyzes aim patterns for unnaturally consistent tracking behavior.
    /// </summary>
    private void AnalyzePerfectTracking(ulong playerId, List<PlayerAimUpdateEvent> aimHistory)
    {
        if (aimHistory.Count < 30) return;
        
        var recentUpdates = aimHistory.GetRange(aimHistory.Count - 30, 30);
        var (avgYaw, avgPitch, significantChanges) = CalculateAverageChanges(recentUpdates);
        
        if (significantChanges > 15)
        {
            var (yawVariance, pitchVariance) = CalculateVariances(recentUpdates, avgYaw, avgPitch);
            
            if (yawVariance < 0.001f && pitchVariance < 0.001f && avgYaw > 2.0f)
            {
                IncreaseSuspicion(playerId, 3, "Extremely consistent aim patterns detected (possible aimbot)");
            }
        }
    }
    
    /// <summary>
    /// Calculates average aim changes for significant movements.
    /// </summary>
    private (float avgYaw, float avgPitch, int significantChanges) CalculateAverageChanges(List<PlayerAimUpdateEvent> updates)
    {
        float avgYawChange = 0f;
        float avgPitchChange = 0f;
        int significantChanges = 0;
        
        for (int i = 1; i < updates.Count; i++)
        {
            float yawChange = Mathf.Abs(Mathf.DeltaAngle(updates[i - 1].Yaw, updates[i].Yaw));
            float pitchChange = Mathf.Abs(Mathf.DeltaAngle(updates[i - 1].Pitch, updates[i].Pitch));
            
            if (yawChange > 0.5f || pitchChange > 0.5f)
            {
                avgYawChange += yawChange;
                avgPitchChange += pitchChange;
                significantChanges++;
            }
        }
        
        if (significantChanges > 0)
        {
            avgYawChange /= significantChanges;
            avgPitchChange /= significantChanges;
        }
        
        return (avgYawChange, avgPitchChange, significantChanges);
    }
    
    /// <summary>
    /// Calculates variance in aim changes to detect robotic behavior.
    /// </summary>
    private (float yawVariance, float pitchVariance) CalculateVariances(List<PlayerAimUpdateEvent> updates, float avgYaw, float avgPitch)
    {
        float yawVariance = 0f;
        float pitchVariance = 0f;
        int varianceCount = 0;
        
        for (int i = 1; i < updates.Count; i++)
        {
            float yawChange = Mathf.Abs(Mathf.DeltaAngle(updates[i - 1].Yaw, updates[i].Yaw));
            float pitchChange = Mathf.Abs(Mathf.DeltaAngle(updates[i - 1].Pitch, updates[i].Pitch));
            
            if (yawChange > 0.5f || pitchChange > 0.5f)
            {
                yawVariance += Mathf.Pow(yawChange - avgYaw, 2);
                pitchVariance += Mathf.Pow(pitchChange - avgPitch, 2);
                varianceCount++;
            }
        }
        
        if (varianceCount > 0)
        {
            yawVariance /= varianceCount;
            pitchVariance /= varianceCount;
        }
        
        return (yawVariance, pitchVariance);
    }
    
    /// <summary>
    /// Increases player suspicion score and logs the reason.
    /// </summary>
    private void IncreaseSuspicion(ulong playerId, int amount, string reason)
    {
        if (!playerSuspicionScores.ContainsKey(playerId))
        {
            playerSuspicionScores[playerId] = 0;
        }
        
        playerSuspicionScores[playerId] += amount;
        Debug.Log($"Player {playerId} suspicion increased by {amount}: {reason} (Total: {playerSuspicionScores[playerId]})");
        
        if (playerSuspicionScores[playerId] >= 50)
        {
            Debug.LogError($"Player {playerId} flagged for potential cheating! Suspicion score: {playerSuspicionScores[playerId]}");
        }
    }
    
    /// <summary>
    /// Applies time-based decay to suspicion scores.
    /// </summary>
    private void ApplySuspicionDecay(ulong playerId, float currentTime)
    {
        if (!lastSuspicionDecay.ContainsKey(playerId))
        {
            lastSuspicionDecay[playerId] = currentTime;
            return;
        }
        
        float timeSinceLastDecay = currentTime - lastSuspicionDecay[playerId];
        
        if (timeSinceLastDecay >= suspicionDecayInterval && 
            playerSuspicionScores.ContainsKey(playerId) && 
            playerSuspicionScores[playerId] > 0)
        {
            playerSuspicionScores[playerId] = Mathf.Max(0, playerSuspicionScores[playerId] - suspicionDecayRate);
            lastSuspicionDecay[playerId] = currentTime;
            
            if (playerSuspicionScores[playerId] > 0)
            {
                Debug.Log($"Player {playerId} suspicion decayed by {suspicionDecayRate} (Total: {playerSuspicionScores[playerId]})");
            }
        }
    }
    
    public int GetPlayerSuspicionScore(ulong playerId)
    {
        return playerSuspicionScores.TryGetValue(playerId, out int score) ? score : 0;
    }
    
    public void ClearPlayerData(ulong playerId)
    {
        playerAimHistory.Remove(playerId);
        playerSuspicionScores.Remove(playerId);
        lastSuspicionDecay.Remove(playerId);
        rapidAimConsecutiveCount.Remove(playerId);
    }
    
    public void ReportSuspiciousActivity(ulong playerId, string activity, int suspicionIncrease)
    {
        if (!IsServer) return;
        
        IncreaseSuspicion(playerId, suspicionIncrease, $"Suspicious activity: {activity}");
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
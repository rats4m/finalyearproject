using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class HostMigrationManager : NetworkBehaviour
{
    public static HostMigrationManager Instance { get; private set; }
    
    [Header("Host Migration Settings")]
    [SerializeField] private float migrationTimeout = 10f;
    [SerializeField] private bool enableAutomaticMigration = true;
    
    private bool isMigrationInProgress = false;
    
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
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
            NetworkManager.Singleton.OnServerStopped += OnServerStopped;
        }
    }
    
    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
            NetworkManager.Singleton.OnServerStopped -= OnServerStopped;
        }
    }
    
    private void OnClientDisconnect(ulong clientId)
    {
        if (!IsServer) return;
        
        Debug.Log($"Client {clientId} disconnected");
        
        // Check if the disconnected client was the host
        if (clientId == NetworkManager.Singleton.LocalClientId && IsHost)
        {
            Debug.Log("Host is disconnecting, initiating migration...");
            if (enableAutomaticMigration)
            {
                StartCoroutine(InitiateMigration());
            }
        }
    }
    
    private void OnServerStopped(bool wasHost)
    {
        if (wasHost && !isMigrationInProgress)
        {
            Debug.Log("Server stopped unexpectedly, attempting to reconnect...");
            if (enableAutomaticMigration)
            {
                StartCoroutine(AttemptReconnection());
            }
        }
    }
    
    private IEnumerator InitiateMigration()
    {
        isMigrationInProgress = true;
        
        Debug.Log("Starting host migration process...");
        
        // Notify all clients about the migration
        NotifyClientsOfMigrationClientRpc();
        
        // Wait a moment for the notification to reach all clients
        yield return new WaitForSeconds(1f);
        
        // Find the next suitable host (client with lowest ID)
        ulong newHostId = FindNewHost();
        
        if (newHostId != 0)
        {
            Debug.Log($"Migrating host to client {newHostId}");
            
            // In a real implementation, you would:
            // 1. Save current game state
            // 2. Transfer state to new host
            // 3. Restart server on new host
            
            // For now, we'll just restart as a new host
            StartCoroutine(RestartAsNewHost());
        }
        else
        {
            Debug.LogError("No suitable new host found!");
            // Gracefully shut down
            NetworkManager.Singleton.Shutdown();
        }
        
        isMigrationInProgress = false;
    }
    
    private ulong FindNewHost()
    {
        // Find the client with the lowest ID (oldest connection)
        ulong lowestId = ulong.MaxValue;
        bool foundSuitableHost = false;
        
        foreach (var client in NetworkManager.Singleton.ConnectedClients)
        {
            if (client.Key != NetworkManager.Singleton.LocalClientId && client.Key < lowestId)
            {
                lowestId = client.Key;
                foundSuitableHost = true;
            }
        }
        
        return foundSuitableHost ? lowestId : 0;
    }
    
    [ClientRpc]
    private void NotifyClientsOfMigrationClientRpc()
    {
        if (!IsHost)
        {
            Debug.Log("Host migration in progress...");
            // Show UI notification to players
            ShowMigrationNotification("Host is migrating, please wait...");
        }
    }
    
    private IEnumerator RestartAsNewHost()
    {
        // Shutdown current network session
        NetworkManager.Singleton.Shutdown();
        
        // Wait for shutdown to complete
        yield return new WaitForSeconds(2f);
        
        // Restart as host
        if (NetworkManager.Singleton.StartHost())
        {
            Debug.Log("Successfully restarted as new host");
            ShowMigrationNotification("Host migration completed!");
        }
        else
        {
            Debug.LogError("Failed to restart as host");
            ShowMigrationNotification("Host migration failed. Please restart manually.");
        }
    }
    
    private IEnumerator AttemptReconnection()
    {
        isMigrationInProgress = true;
        
        Debug.Log("Attempting to reconnect...");
        ShowMigrationNotification("Connection lost, attempting to reconnect...");
        
        // Wait a moment before trying to reconnect
        yield return new WaitForSeconds(3f);
        
        // Try to reconnect as client first
        bool reconnected = false;
        float timeoutTimer = 0f;
        
        while (!reconnected && timeoutTimer < migrationTimeout)
        {
            if (NetworkManager.Singleton.StartClient())
            {
                reconnected = true;
                Debug.Log("Successfully reconnected as client");
                ShowMigrationNotification("Reconnected successfully!");
            }
            else
            {
                yield return new WaitForSeconds(1f);
                timeoutTimer += 1f;
            }
        }
        
        // If couldn't reconnect as client, try to become host
        if (!reconnected)
        {
            Debug.Log("Could not reconnect as client, attempting to become host...");
            
            if (NetworkManager.Singleton.StartHost())
            {
                Debug.Log("Successfully became new host");
                ShowMigrationNotification("Became new host!");
                reconnected = true;
            }
        }
        
        if (!reconnected)
        {
            Debug.LogError("All reconnection attempts failed");
            ShowMigrationNotification("Connection could not be restored. Please restart the game.");
        }
        
        isMigrationInProgress = false;
    }
    
    private void ShowMigrationNotification(string message)
    {
        // In a real implementation, this would show a UI notification
        Debug.Log($"[HOST MIGRATION] {message}");
        
        // You could extend this to show actual UI notifications
        // For example, updating a UI text element or showing a popup
    }
    
    // Public method to manually trigger migration (for testing)
    [ContextMenu("Test Host Migration")]
    public void TestHostMigration()
    {
        if (IsServer)
        {
            StartCoroutine(InitiateMigration());
        }
    }
    
    // Public method to get migration status
    public bool IsMigrationInProgress()
    {
        return isMigrationInProgress;
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages network connection UI including host/client buttons and connection status.
/// Handles host migration notifications and connection state display.
/// </summary>
public class NetworkUI : MonoBehaviour
{
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button disconnectButton;
    [SerializeField] private GameObject buttonPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject migrationNotification;
    [SerializeField] private TextMeshProUGUI migrationText;

    void Awake()
    {
        hostButton.onClick.AddListener(() =>
        {
            NetworkManager.Singleton.StartHost();
            UpdateUI();
        });

        clientButton.onClick.AddListener(() =>
        {
            NetworkManager.Singleton.StartClient();
            UpdateUI();
        });
        
        if (disconnectButton != null)
        {
            disconnectButton.onClick.AddListener(() =>
            {
                NetworkManager.Singleton.Shutdown();
                UpdateUI();
            });
        }
    }
    
    void Start()
    {
        UpdateUI();
        SubscribeToNetworkEvents();
    }
    
    /// <summary>
    /// Subscribes to network manager events.
    /// </summary>
    private void SubscribeToNetworkEvents()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.Singleton.OnServerStarted += OnServerStarted;
            NetworkManager.Singleton.OnServerStopped += OnServerStopped;
        }
    }
    
    void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
            NetworkManager.Singleton.OnServerStopped -= OnServerStopped;
        }
    }
    
    private void OnClientConnected(ulong clientId)
    {
        UpdateUI();
    }
    
    private void OnClientDisconnected(ulong clientId)
    {
        UpdateUI();
    }
    
    private void OnServerStarted()
    {
        UpdateUI();
    }
    
    private void OnServerStopped(bool wasHost)
    {
        UpdateUI();
        if (wasHost)
        {
            ShowMigrationNotification("Host connection lost. Attempting migration...");
        }
    }
    
    /// <summary>
    /// Updates UI elements based on current network state.
    /// </summary>
    private void UpdateUI()
    {
        bool isNetworkActive = NetworkManager.Singleton != null && 
                              (NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsClient);
        
        UpdateButtonVisibility(isNetworkActive);
        UpdateStatusText(isNetworkActive);
    }
    
    /// <summary>
    /// Updates button panel and disconnect button visibility.
    /// </summary>
    private void UpdateButtonVisibility(bool isNetworkActive)
    {
        if (buttonPanel != null)
            buttonPanel.SetActive(!isNetworkActive);
            
        if (disconnectButton != null)
            disconnectButton.gameObject.SetActive(isNetworkActive);
    }
    
    /// <summary>
    /// Updates connection status text display.
    /// </summary>
    private void UpdateStatusText(bool isNetworkActive)
    {
        if (statusText == null) return;
        
        if (!isNetworkActive)
        {
            statusText.text = "Not Connected";
        }
        else if (NetworkManager.Singleton.IsHost)
        {
            int playerCount = NetworkManager.Singleton.ConnectedClients.Count;
            statusText.text = $"Host - {playerCount} Player{(playerCount != 1 ? "s" : "")} Connected";
        }
        else if (NetworkManager.Singleton.IsClient)
        {
            statusText.text = "Connected as Client";
        }
    }
    
    /// <summary>
    /// Displays host migration notification with specified message.
    /// </summary>
    public void ShowMigrationNotification(string message)
    {
        if (migrationNotification != null && migrationText != null)
        {
            migrationText.text = message;
            migrationNotification.SetActive(true);
            Invoke(nameof(HideMigrationNotification), 5f);
        }
    }
    
    private void HideMigrationNotification()
    {
        if (migrationNotification != null)
        {
            migrationNotification.SetActive(false);
        }
    }
    
    /// <summary>
    /// Monitors host migration status and updates notifications.
    /// </summary>
    void Update()
    {
        if (HostMigrationManager.Instance != null && HostMigrationManager.Instance.IsMigrationInProgress())
        {
            if (migrationNotification != null && !migrationNotification.activeInHierarchy)
            {
                ShowMigrationNotification("Host migration in progress...");
            }
        }
    }
}

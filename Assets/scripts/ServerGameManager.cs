using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Manages server-side game systems including visibility updates.
/// Coordinates periodic visibility calculations for anti-wallhack measures.
/// </summary>
public class ServerGameManager : NetworkBehaviour
{
    public static ServerGameManager Instance { get; private set; }
    
    [Header("Settings")]
    [SerializeField] private float visibilityUpdateRate = 10f;
    
    private float visibilityTimer = 0f;
    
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
        
        Debug.Log("ServerGameManager initialized on server");
    }
    
    void Update()
    {
        if (!IsServer) return;
        
        visibilityTimer += Time.deltaTime;
        if (visibilityTimer >= 1f / visibilityUpdateRate)
        {
            UpdatePlayerVisibility();
            visibilityTimer = 0f;
        }
    }
    
    /// <summary>
    /// Updates player visibility through the VisibilityManager.
    /// </summary>
    private void UpdatePlayerVisibility()
    {
        if (VisibilityManager.Instance != null)
        {
            VisibilityManager.Instance.UpdateAllPlayerVisibility();
        }
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
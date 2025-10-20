using SQLite;
using System.IO;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Manages gameplay event logging to SQLite database.
/// Handles shot, damage, and aim tracking data for analysis.
/// </summary>
public class LoggingService : NetworkBehaviour
{
    public static LoggingService Instance { get; private set; }
    
    [Header("Settings")]
    [SerializeField] private string databaseFileName = "gameplay_logs.sqlite";
    
    private SQLiteConnection database;
    private string databasePath;
    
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
        
        InitializeDatabase();
    }
    
    /// <summary>
    /// Initializes SQLite database and creates required tables.
    /// </summary>
    private void InitializeDatabase()
    {
        string projectRoot = Path.Combine(Application.dataPath, "..");
        string dashboardPath = Path.Combine(projectRoot, "FYP_Dashboard");
        
        CreateDirectoryIfNotExists(dashboardPath);
        databasePath = Path.Combine(dashboardPath, databaseFileName);
        
        try
        {
            database = new SQLiteConnection(databasePath);
            CreateTables();
            Debug.Log($"Database initialized at: {databasePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to initialize database: {e.Message}");
        }
    }
    
    /// <summary>
    /// Creates directory if it doesn't exist.
    /// </summary>
    private void CreateDirectoryIfNotExists(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
            Debug.Log($"Created FYP_Dashboard directory at: {path}");
        }
    }
    
    /// <summary>
    /// Creates database tables for event logging.
    /// </summary>
    private void CreateTables()
    {
        database.CreateTable<ShotEvent>();
        database.CreateTable<PlayerDamagedEvent>();
        database.CreateTable<PlayerAimUpdateEvent>();
    }
    
    /// <summary>
    /// Logs shot fired event to database.
    /// </summary>
    public void LogShotFired(ShotEvent shotEvent)
    {
        if (!IsServer || database == null) return;
        
        try
        {
            shotEvent.Timestamp = (float)NetworkManager.Singleton.ServerTime.Time;
            database.Insert(shotEvent);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to log shot event: {e.Message}");
        }
    }
    
    /// <summary>
    /// Logs player damage event to database.
    /// </summary>
    public void LogPlayerDamaged(PlayerDamagedEvent damageEvent)
    {
        if (!IsServer || database == null) return;
        
        try
        {
            damageEvent.Timestamp = (float)NetworkManager.Singleton.ServerTime.Time;
            database.Insert(damageEvent);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to log damage event: {e.Message}");
        }
    }
    
    /// <summary>
    /// Logs player aim update and sends to heuristics engine for analysis.
    /// </summary>
    public void LogPlayerAimUpdate(PlayerAimUpdateEvent aimEvent)
    {
        if (!IsServer || database == null) return;
        
        try
        {
            aimEvent.Timestamp = (float)NetworkManager.Singleton.ServerTime.Time;
            database.Insert(aimEvent);
            
            if (HeuristicsEngine.Instance != null)
            {
                HeuristicsEngine.Instance.AnalyzeAimUpdate(aimEvent);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to log aim update: {e.Message}");
        }
    }
    
    void OnDestroy()
    {
        if (database != null)
        {
            database.Close();
            database = null;
        }
        
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
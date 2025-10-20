using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class WallhackController : NetworkBehaviour
{
    [Header("Settings")]
    [SerializeField] private readonly float wallhackRange = 100f;
    [SerializeField] private LayerMask targetLayerMask = -1;
    [SerializeField] private readonly Color wallhackColor = new Color(1f, 0f, 0f, 0.7f); // Red with transparency
    [SerializeField] private readonly KeyCode toggleKey = KeyCode.V; // V for wallhack toggle
    
    [Header("Materials")]
    [SerializeField] private Material wallhackMaterial;
    
    private PlayerInput playerInput;
    private Camera playerCamera;
    private bool wallhackEnabled = false;
    private bool wallhackModeActive = false;
    
    // Track players and their original materials
    private Dictionary<PlayerHealth, PlayerData> trackedPlayers = new Dictionary<PlayerHealth, PlayerData>();
    
    private class PlayerData
    {
        public Renderer[] renderers;
        public Material[][] originalMaterials;
        public bool isHighlighted;
    }
    
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            this.enabled = false;
            return;
        }

        playerInput = GetComponent<PlayerInput>();
        playerCamera = GetComponentInChildren<Camera>();
        
        if (playerCamera == null)
        {
            Debug.LogError("WallhackController: Camera not found!", this);
            this.enabled = false;
            return;
        }
        
        // Create wallhack material if not assigned
        if (wallhackMaterial == null)
        {
            CreateWallhackMaterial();
        }
        
        Debug.Log($"WallhackController: Press {toggleKey} to toggle wallhack mode");
    }
    
    private void CreateWallhackMaterial()
    {
        // Try multiple shader approaches for maximum compatibility
        Shader wallhackShader = Shader.Find("GUI/Text Shader") ??
                               Shader.Find("Sprites/Default") ??
                               Shader.Find("Unlit/Color") ??
                               Shader.Find("Standard");
        
        wallhackMaterial = new Material(wallhackShader)
        {
            color = wallhackColor
        };
        
        // CRITICAL: Force rendering through walls by overriding depth test completely
        wallhackMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
        wallhackMaterial.SetInt("_ZWrite", 0);
        wallhackMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        
        // Use very high render queue to ensure it renders last (after all geometry)
        wallhackMaterial.renderQueue = 4000; // Overlay queue - renders on top of everything
        
        // Ensure proper transparency
        if (wallhackMaterial.HasProperty("_Mode"))
        {
            wallhackMaterial.SetInt("_Mode", 2); // Fade mode
        }
        
        // Force blend mode for transparency
        wallhackMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        wallhackMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        
        // Disable all depth-related keywords that might interfere
        wallhackMaterial.DisableKeyword("_ALPHATEST_ON");
        wallhackMaterial.EnableKeyword("_ALPHABLEND_ON");
        wallhackMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        wallhackMaterial.DisableKeyword("_NORMALMAP");
        
        Debug.Log($"Created enhanced wallhack material with shader: {wallhackShader.name}, RenderQueue: {wallhackMaterial.renderQueue}");
    }
    
    
    void Update()
    {
        // Toggle wallhack with key press
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleWallhack();
        }
        
        if (wallhackEnabled)
        {
            UpdateWallhackVisuals();
        }
    }
    
    private void ToggleWallhack()
    {
        wallhackEnabled = !wallhackEnabled;
        wallhackModeActive = wallhackEnabled;
        
        if (wallhackEnabled)
        {
            Debug.Log("🔍 Wallhack ENABLED - You can now see players through walls");
            StartCoroutine(FindAndTrackPlayers());
            
            // Report wallhack usage to server for anti-cheat detection
            ReportWallhackUsageServerRpc(true);
        }
        else
        {
            Debug.Log("🔍 Wallhack DISABLED");
            DisableAllWallhackEffects();
            ReportWallhackUsageServerRpc(false);
        }
        
        // Notify UI component if it exists
        var wallhackUI = GetComponent<WallhackUI>();
        if (wallhackUI != null)
        {
            wallhackUI.OnWallhackToggled(wallhackEnabled);
        }
    }
    
    [ServerRpc]
    private void ReportWallhackUsageServerRpc(bool enabled)
    {
        if (!IsServer) return;
        
        if (enabled)
        {
            Debug.LogWarning($"⚠️ Player {NetworkObjectId} ENABLED wallhack! This should be detected by anti-cheat.");
            
            // Report to heuristics engine for analysis
            if (HeuristicsEngine.Instance != null)
            {
                // This would be suspicious behavior in a real scenario
                HeuristicsEngine.Instance.ReportSuspiciousActivity(NetworkObjectId, "Wallhack usage detected", 10);
            }
        }
        else
        {
            Debug.Log($"Player {NetworkObjectId} disabled wallhack.");
        }
    }
    
    private IEnumerator FindAndTrackPlayers()
    {
        while (wallhackEnabled)
        {
            UpdateTrackedPlayers();
            yield return new WaitForSeconds(0.5f); // Update every half second
        }
    }
    
    private void UpdateTrackedPlayers()
    {
        // Find all players in range
        PlayerHealth[] allPlayers = FindObjectsOfType<PlayerHealth>();
        
        // Remove players that are no longer valid
        List<PlayerHealth> toRemove = new List<PlayerHealth>();
        foreach (var kvp in trackedPlayers)
        {
            if (kvp.Key == null || Vector3.Distance(transform.position, kvp.Key.transform.position) > wallhackRange)
            {
                toRemove.Add(kvp.Key);
            }
        }
        
        toRemove.ForEach(StopTrackingPlayer);
        
        // Add new players in range
        foreach (var player in allPlayers)
        {
            if (player.transform.root == transform.root) continue; // Skip self
            
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance <= wallhackRange && !trackedPlayers.ContainsKey(player))
            {
                StartTrackingPlayer(player);
            }
        }
    }
    
    private void StartTrackingPlayer(PlayerHealth player)
    {
        var renderers = player.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        
        var playerData = new PlayerData
        {
            renderers = renderers,
            originalMaterials = new Material[renderers.Length][],
            isHighlighted = false
        };
        
        // Store original materials
        for (int i = 0; i < renderers.Length; i++)
        {
            playerData.originalMaterials[i] = renderers[i].materials;
        }
        
        trackedPlayers[player] = playerData;
        Debug.Log($"Started tracking player: {player.name}");
    }
    
    private void StopTrackingPlayer(PlayerHealth player)
    {
        if (!trackedPlayers.TryGetValue(player, out PlayerData playerData)) return;
        
        // Restore original materials
        RestorePlayerMaterials(player, playerData);
        
        
        trackedPlayers.Remove(player);
    }
    
    private void UpdateWallhackVisuals()
    {
        foreach (var kvp in trackedPlayers)
        {
            var player = kvp.Key;
            var playerData = kvp.Value;
            
            if (player == null || playerData.renderers == null) continue;
            
            // Check if player is behind a wall
            bool isBehindWall = IsPlayerBehindWall(player.transform.position);
            
            if (isBehindWall && !playerData.isHighlighted)
            {
                // Apply wallhack effect
                ApplyWallhackEffect(player, playerData);
                playerData.isHighlighted = true;
            }
            else if (!isBehindWall && playerData.isHighlighted)
            {
                // Remove wallhack effect
                RestorePlayerMaterials(player, playerData);
                playerData.isHighlighted = false;
            }
        }
    }
    
    private bool IsPlayerBehindWall(Vector3 targetPos)
    {
        Vector3 direction = (targetPos - playerCamera.transform.position).normalized;
        float distance = Vector3.Distance(playerCamera.transform.position, targetPos);
        
        // Raycast to check if there's an obstacle
        if (Physics.Raycast(playerCamera.transform.position, direction, out RaycastHit hit, distance))
        {
            // If we hit something that's not the player, they're behind a wall
            return hit.collider.GetComponent<PlayerHealth>() == null;
        }
        
        return false;
    }
    
    private void ApplyWallhackEffect(PlayerHealth player, PlayerData playerData)
    {
        // Method 1: Change materials to see through walls using primary material
        for (int i = 0; i < playerData.renderers.Length; i++)
        {
            var renderer = playerData.renderers[i];
            if (renderer != null)
            {
                Material[] wallhackMaterials = new Material[renderer.materials.Length];
                for (int j = 0; j < wallhackMaterials.Length; j++)
                {
                    wallhackMaterials[j] = wallhackMaterial;
                }
                renderer.materials = wallhackMaterials;
                
                // Force additional renderer settings for visibility
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.allowOcclusionWhenDynamic = false;
                
                // Try to ensure it renders in front
                if (renderer.gameObject.layer != 0)
                {
                    Debug.Log($"Renderer on layer {renderer.gameObject.layer}, might affect visibility");
                }
            }
        }
        
        
        Debug.Log($"Applied wallhack effect to {player.name} with {playerData.renderers.Length} renderers");
    }
    
    
    private void RestorePlayerMaterials(PlayerHealth _, PlayerData playerData)
    {
        // Restore original materials
        for (int i = 0; i < playerData.renderers.Length; i++)
        {
            var renderer = playerData.renderers[i];
            if (renderer != null && i < playerData.originalMaterials.Length)
            {
                renderer.materials = playerData.originalMaterials[i];
            }
        }
        
    }
    
    private void DisableAllWallhackEffects()
    {
        foreach (var kvp in trackedPlayers.ToArray())
        {
            StopTrackingPlayer(kvp.Key);
        }
        trackedPlayers.Clear();
    }
    
    void OnDisable()
    {
        DisableAllWallhackEffects();
    }
    
    void OnDestroy()
    {
        DisableAllWallhackEffects();
    }
    
    void OnDrawGizmosSelected()
    {
        // Visualize wallhack range in editor
        Gizmos.color = wallhackEnabled ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, wallhackRange);
        
        if (wallhackEnabled)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 2, Vector3.one * 0.5f);
        }
    }
    
    // Public method to check if wallhack is active (for anti-cheat detection)
    public bool IsWallhackActive()
    {
        return wallhackEnabled && wallhackModeActive;
    }
    
    // Method to get wallhack usage statistics (for anti-cheat logging)
    public int GetActiveWallhackTargets()
    {
        if (!wallhackEnabled) return 0;
        
        int highlightedCount = 0;
        foreach (var playerData in trackedPlayers.Values)
        {
            if (playerData.isHighlighted) highlightedCount++;
        }
        return highlightedCount;
    }
    
    // Debug methods
    [ContextMenu("Test Wallhack Toggle")]
    public void TestWallhackToggle()
    {
        ToggleWallhack();
    }
    
    [ContextMenu("Debug Wallhack Material")]
    public void DebugWallhackMaterial()
    {
        if (wallhackMaterial != null)
        {
            Debug.Log($"Wallhack Material Debug:");
            Debug.Log($"  Shader: {wallhackMaterial.shader.name}");
            Debug.Log($"  Color: {wallhackMaterial.color}");
            Debug.Log($"  Render Queue: {wallhackMaterial.renderQueue}");
            Debug.Log($"  ZTest: {wallhackMaterial.GetInt("_ZTest")}");
            Debug.Log($"  ZWrite: {wallhackMaterial.GetInt("_ZWrite")}");
        }
        else
        {
            Debug.LogWarning("Wallhack material is null!");
        }
    }
    
    [ContextMenu("Debug Tracked Players")]
    public void DebugTrackedPlayers()
    {
        Debug.Log($"Tracked Players: {trackedPlayers.Count}");
        foreach (var kvp in trackedPlayers)
        {
            var player = kvp.Key;
            var data = kvp.Value;
            bool isBehindWall = IsPlayerBehindWall(player.transform.position);
            Debug.Log($"  {player.name}: Highlighted={data.isHighlighted}, BehindWall={isBehindWall}, Renderers={data.renderers.Length}");
            
            if (data.isHighlighted)
            {
                if (data.renderers.Length > 0 && data.renderers[0] != null)
                {
                    var firstRenderer = data.renderers[0];
                    Debug.Log($"    First renderer material: {firstRenderer.material.name}, RenderQueue: {firstRenderer.material.renderQueue}");
                }
            }
        }
    }
    
    [ContextMenu("Force Test Wallhack on All Players")]
    public void ForceTestWallhack()
    {
        Debug.Log("=== FORCE TESTING WALLHACK ===");
        
        if (!wallhackEnabled)
        {
            Debug.Log("Enabling wallhack for testing...");
            ToggleWallhack();
        }
        
        // Force highlight all tracked players regardless of wall detection
        foreach (var kvp in trackedPlayers)
        {
            var player = kvp.Key;
            var playerData = kvp.Value;
            
            if (player != null && !playerData.isHighlighted)
            {
                Debug.Log($"Force highlighting {player.name}");
                ApplyWallhackEffect(player, playerData);
                playerData.isHighlighted = true;
            }
        }
        
        Debug.Log("=== FORCE TEST COMPLETE ===");
    }
    
    [ContextMenu("List All Available Shaders")]
    public void ListAvailableShaders()
    {
        string[] shaderNames = {
            "GUI/Text Shader",
            "Sprites/Default", 
            "Unlit/Color",
            "Unlit/Transparent",
            "Legacy Shaders/Transparent/Diffuse",
            "Standard",
            "Unlit/Texture",
            "UI/Default"
        };
        
        Debug.Log("=== AVAILABLE SHADERS ===");
        foreach (string shaderName in shaderNames)
        {
            Shader shader = Shader.Find(shaderName);
            Debug.Log($"{shaderName}: {(shader != null ? "FOUND" : "NOT FOUND")}");
        }
    }
}
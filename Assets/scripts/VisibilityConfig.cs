using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Configuration settings for visibility culling system.
/// Defines occlusion layers, distance limits, and raycast parameters.
/// </summary>
public class VisibilityConfig : NetworkBehaviour
{
    public static VisibilityConfig Instance { get; private set; }
    
    [Header("Occlusion Settings")]
    [SerializeField] private LayerMask occlusionLayers = -1;
    [SerializeField] private float maxVisibilityDistance = 100f;
    [SerializeField] private float raycastOffset = 0.1f;
    
    public LayerMask OcclusionLayers => occlusionLayers;
    public float MaxVisibilityDistance => maxVisibilityDistance;
    public float RaycastOffset => raycastOffset;
    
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
        
        Debug.Log($"VisibilityConfig initialized: Occlusion Layers = {occlusionLayers.value}, Max Distance = {maxVisibilityDistance}m");
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
using UnityEngine;

/// <summary>
/// Manages player spawn locations with configurable boundaries and exclusion zones.
/// Provides random spawn point generation within defined map limits.
/// </summary>
public class SpawnManager : MonoBehaviour
{
    public static SpawnManager Instance { get; private set; }

    [Header("Map Boundaries")]
    [SerializeField] private float mapBoundsX = 24f;
    [SerializeField] private float mapBoundsZ = 24f;

    [Header("Exclusion Zone")]
    [SerializeField] private Vector3 exclusionZoneCenter = Vector3.zero;
    [SerializeField] private Vector3 exclusionZoneSize = new Vector2(5f, 5f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    /// <summary>
    /// Generates a random spawn point within map boundaries, avoiding exclusion zones.
    /// </summary>
    public Vector3 GetRandomSpawnPoint()
    {
        Vector3 spawnPoint;
        int attempts = 0;
        const int maxAttempts = 100;

        do
        {
            float randomX = Random.Range(-mapBoundsX, mapBoundsX);
            float randomZ = Random.Range(-mapBoundsZ, mapBoundsZ);
            spawnPoint = new Vector3(randomX, 1f, randomZ);
            attempts++;
            
            if (attempts > maxAttempts)
            {
                Debug.LogError("Failed to find a valid spawn point after 100 attempts!");
                return new Vector3(0, 1, 0);
            }
        } 
        while (IsInExclusionZone(spawnPoint));

        return spawnPoint;
    }

    /// <summary>
    /// Checks if a point is within the configured exclusion zone.
    /// </summary>
    private bool IsInExclusionZone(Vector3 point)
    {
        return point.x >= exclusionZoneCenter.x - exclusionZoneSize.x &&
               point.x <= exclusionZoneCenter.x + exclusionZoneSize.x &&
               point.z >= exclusionZoneCenter.z - exclusionZoneSize.z &&
               point.z <= exclusionZoneCenter.z + exclusionZoneSize.z;
    }
}

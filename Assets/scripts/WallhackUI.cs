using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class WallhackUI : NetworkBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject wallhackIndicator;
    [SerializeField] private TextMeshProUGUI wallhackStatusText;
    [SerializeField] private Image wallhackStatusIcon;
    [SerializeField] private TextMeshProUGUI targetsCountText;
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private TextMeshProUGUI instructionText;
    
    [Header("Visual Settings")]
    [SerializeField] private Color activeColor = Color.red;
    [SerializeField] private Color inactiveColor = Color.gray;
    [SerializeField] private float pulseSpeed = 2f;
    
    private WallhackController wallhackController;
    private bool isWallhackActive = false;
    private float pulseTimer = 0f;
    
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            this.enabled = false;
            return;
        }
        
        wallhackController = GetComponent<WallhackController>();
        
        if (wallhackController == null)
        {
            Debug.LogError("WallhackUI: WallhackController not found!", this);
            this.enabled = false;
            return;
        }
        
        InitializeUI();
    }
    
    private void InitializeUI()
    {
        // Show instructions
        if (instructionPanel != null && instructionText != null)
        {
            instructionText.text = "Press V to toggle Wallhack\n(For anti-cheat testing)";
            instructionPanel.SetActive(true);
            
            // Hide instructions after 5 seconds
            Invoke(nameof(HideInstructions), 5f);
        }
        
        UpdateUI();
    }
    
    private void HideInstructions()
    {
        if (instructionPanel != null)
        {
            instructionPanel.SetActive(false);
        }
    }
    
    void Update()
    {
        if (wallhackController == null) return;
        
        bool currentlyActive = wallhackController.IsWallhackActive();
        
        if (currentlyActive != isWallhackActive)
        {
            isWallhackActive = currentlyActive;
            UpdateUI();
        }
        
        if (isWallhackActive)
        {
            UpdateActiveVisuals();
            UpdateTargetCount();
        }
    }
    
    private void UpdateUI()
    {
        if (wallhackIndicator != null)
        {
            wallhackIndicator.SetActive(isWallhackActive);
        }
        
        if (wallhackStatusText != null)
        {
            wallhackStatusText.text = isWallhackActive ? "WALLHACK ACTIVE" : "Wallhack Off";
            wallhackStatusText.color = isWallhackActive ? activeColor : inactiveColor;
        }
        
        if (wallhackStatusIcon != null)
        {
            wallhackStatusIcon.color = isWallhackActive ? activeColor : inactiveColor;
        }
    }
    
    private void UpdateActiveVisuals()
    {
        // Pulse effect when wallhack is active
        pulseTimer += Time.deltaTime * pulseSpeed;
        float alpha = (Mathf.Sin(pulseTimer) + 1f) * 0.5f * 0.3f + 0.7f; // Pulse between 0.7 and 1.0 alpha
        
        if (wallhackStatusText != null)
        {
            Color currentColor = wallhackStatusText.color;
            currentColor.a = alpha;
            wallhackStatusText.color = currentColor;
        }
        
        if (wallhackStatusIcon != null)
        {
            Color currentColor = wallhackStatusIcon.color;
            currentColor.a = alpha;
            wallhackStatusIcon.color = currentColor;
        }
    }
    
    private void UpdateTargetCount()
    {
        if (targetsCountText != null && wallhackController != null)
        {
            int targetCount = wallhackController.GetActiveWallhackTargets();
            targetsCountText.text = $"Targets: {targetCount}";
            
            // Change color based on target count
            if (targetCount > 0)
            {
                targetsCountText.color = Color.yellow;
            }
            else
            {
                targetsCountText.color = Color.white;
            }
        }
    }
    
    // Method to show temporary notification
    public void ShowNotification(string message, float duration = 3f)
    {
        if (instructionPanel != null && instructionText != null)
        {
            instructionText.text = message;
            instructionPanel.SetActive(true);
            
            // Cancel previous invoke
            CancelInvoke(nameof(HideInstructions));
            
            // Hide after duration
            Invoke(nameof(HideInstructions), duration);
        }
    }
    
    // Called by WallhackController when wallhack is toggled
    public void OnWallhackToggled(bool enabled)
    {
        string message = enabled ? 
            "🔍 WALLHACK ENABLED\nPlayers behind walls are highlighted in red" : 
            "🔍 WALLHACK DISABLED\nNormal view restored";
            
        ShowNotification(message, 2f);
    }
    
    void OnDisable()
    {
        // Ensure UI is hidden when component is disabled
        if (wallhackIndicator != null)
        {
            wallhackIndicator.SetActive(false);
        }
        
        if (instructionPanel != null)
        {
            instructionPanel.SetActive(false);
        }
    }
}
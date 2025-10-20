/**
 * FYP Anti-Cheat Dashboard JavaScript
 * Handles API communication and UI updates
 */

// API Configuration
const API_BASE_URL = 'http://localhost:5000/api';
let currentPlayerFilter = null;

// Initialize dashboard
document.addEventListener('DOMContentLoaded', function() {
    console.log('Dashboard initializing...');
    checkAPIHealth();
    loadPlayers();
    refreshStats();
    
    // Set up periodic updates
    setInterval(checkAPIHealth, 30000); // Check every 30 seconds
    setInterval(refreshStats, 60000);   // Refresh stats every minute
});

/**
 * API Health Check
 */
async function checkAPIHealth() {
    try {
        const response = await fetch(`${API_BASE_URL}/health`);
        const data = await response.json();
        
        if (response.ok && data.status === 'healthy') {
            updateStatus(true, 'API Connected');
        } else {
            updateStatus(false, 'API Unhealthy');
        }
    } catch (error) {
        console.error('Health check failed:', error);
        updateStatus(false, 'API Disconnected');
    }
}

/**
 * Update connection status indicator
 */
function updateStatus(isOnline, message) {
    const statusDot = document.getElementById('statusDot');
    const statusText = document.getElementById('statusText');
    const lastUpdate = document.getElementById('lastUpdate');
    
    statusDot.className = `status-dot ${isOnline ? 'online' : 'offline'}`;
    statusText.textContent = message;
    lastUpdate.textContent = `Last update: ${new Date().toLocaleTimeString()}`;
}

/**
 * Load and display overall statistics
 */
async function refreshStats() {
    const loadingSpinner = document.getElementById('statsLoading');
    loadingSpinner.style.display = 'inline-block';
    
    try {
        const response = await fetch(`${API_BASE_URL}/stats`);
        const data = await response.json();
        
        if (response.ok) {
            document.getElementById('totalShots').textContent = data.total_shots || 0;
            document.getElementById('hitPercentage').textContent = `${data.hit_percentage || 0}%`;
            document.getElementById('totalDamage').textContent = data.total_damage_events || 0;
            document.getElementById('uniquePlayers').textContent = data.unique_players || 0;
        } else {
            showError('Failed to load statistics: ' + data.error);
        }
    } catch (error) {
        console.error('Stats refresh failed:', error);
        showError('Failed to connect to API for statistics');
    } finally {
        loadingSpinner.style.display = 'none';
    }
}

/**
 * Load player list for filtering
 */
async function loadPlayers() {
    try {
        const response = await fetch(`${API_BASE_URL}/players`);
        const data = await response.json();
        
        if (response.ok) {
            const playerSelect = document.getElementById('playerSelect');
            playerSelect.innerHTML = '<option value="">All Players</option>';
            
            data.players.forEach(player => {
                const option = document.createElement('option');
                option.value = player.player_id;
                option.textContent = `Player ${player.player_id} (${player.shots_fired} shots, ${player.hit_percentage}% accuracy)`;
                playerSelect.appendChild(option);
            });
        } else {
            console.error('Failed to load players:', data.error);
        }
    } catch (error) {
        console.error('Player loading failed:', error);
    }
}

/**
 * Load data for selected player
 */
function loadPlayerData() {
    const playerSelect = document.getElementById('playerSelect');
    const selectedPlayer = playerSelect.value;
    currentPlayerFilter = selectedPlayer || null;
    
    if (selectedPlayer) {
        // Find player data from the select options
        const selectedOption = playerSelect.options[playerSelect.selectedIndex];
        const playerInfo = document.getElementById('playerInfo');
        
        if (selectedOption && selectedOption.value) {
            // Extract data from option text (hacky but works for demo)
            const optionText = selectedOption.textContent;
            const shotsMatch = optionText.match(/(\d+) shots/);
            const accuracyMatch = optionText.match(/(\d+\.?\d*)% accuracy/);
            
            document.getElementById('playerShots').textContent = shotsMatch ? shotsMatch[1] : '0';
            document.getElementById('playerHits').textContent = accuracyMatch ? 
                Math.round(parseInt(shotsMatch[1] || 0) * parseFloat(accuracyMatch[1] || 0) / 100) : '0';
            
            playerInfo.style.display = 'block';
            showSuccess(`Loaded data for Player ${selectedPlayer}`);
        }
    } else {
        document.getElementById('playerInfo').style.display = 'none';
        showSuccess('Showing data for all players');
    }
}

/**
 * Load and display shot events
 */
async function loadShots() {
    const hitsOnly = document.getElementById('hitsOnly').checked;
    const limit = document.getElementById('shotsLimit').value;
    const shotsData = document.getElementById('shotsData');
    
    shotsData.innerHTML = '<div class="loading"></div> Loading shot data...';
    
    try {
        let url = `${API_BASE_URL}/shots?limit=${limit}`;
        if (currentPlayerFilter) {
            url += `&player_id=${currentPlayerFilter}`;
        }
        if (hitsOnly) {
            url += '&hits_only=true';
        }
        
        const response = await fetch(url);
        const data = await response.json();
        
        if (response.ok) {
            displayShotsTable(data.shots);
        } else {
            shotsData.innerHTML = `<div class="error">Failed to load shots: ${data.error}</div>`;
        }
    } catch (error) {
        console.error('Shots loading failed:', error);
        shotsData.innerHTML = '<div class="error">Failed to connect to API</div>';
    }
}

/**
 * Display shots in a table
 */
function displayShotsTable(shots) {
    const shotsData = document.getElementById('shotsData');
    
    if (!shots || shots.length === 0) {
        shotsData.innerHTML = '<p style="text-align: center; color: #718096;">No shot data available</p>';
        return;
    }
    
    let html = `
        <table class="data-table">
            <thead>
                <tr>
                    <th>Timestamp</th>
                    <th>Player ID</th>
                    <th>Origin</th>
                    <th>Direction</th>
                    <th>Hit</th>
                    <th>Hit Position</th>
                </tr>
            </thead>
            <tbody>
    `;
    
    shots.forEach(shot => {
        const timestamp = new Date(shot.timestamp * 1000).toLocaleTimeString();
        const origin = `(${shot.origin_x.toFixed(1)}, ${shot.origin_y.toFixed(1)}, ${shot.origin_z.toFixed(1)})`;
        const direction = `(${shot.direction_x.toFixed(2)}, ${shot.direction_y.toFixed(2)}, ${shot.direction_z.toFixed(2)})`;
        const hit = shot.hit ? '✅ Hit' : '❌ Miss';
        const hitPos = shot.hit && shot.hit_x !== null ? 
            `(${shot.hit_x.toFixed(1)}, ${shot.hit_y.toFixed(1)}, ${shot.hit_z.toFixed(1)})` : '-';
        
        html += `
            <tr>
                <td>${timestamp}</td>
                <td>Player ${shot.shooter_id}</td>
                <td>${origin}</td>
                <td>${direction}</td>
                <td>${hit}</td>
                <td>${hitPos}</td>
            </tr>
        `;
    });
    
    html += '</tbody></table>';
    shotsData.innerHTML = html;
}

/**
 * Load and display damage events
 */
async function loadDamage() {
    const limit = document.getElementById('damageLimit').value;
    const damageData = document.getElementById('damageData');
    
    damageData.innerHTML = '<div class="loading"></div> Loading damage data...';
    
    try {
        let url = `${API_BASE_URL}/damage?limit=${limit}`;
        if (currentPlayerFilter) {
            url += `&player_id=${currentPlayerFilter}`;
        }
        
        const response = await fetch(url);
        const data = await response.json();
        
        if (response.ok) {
            displayDamageTable(data.damage_events);
        } else {
            damageData.innerHTML = `<div class="error">Failed to load damage: ${data.error}</div>`;
        }
    } catch (error) {
        console.error('Damage loading failed:', error);
        damageData.innerHTML = '<div class="error">Failed to connect to API</div>';
    }
}

/**
 * Display damage events in a table
 */
function displayDamageTable(damageEvents) {
    const damageData = document.getElementById('damageData');
    
    if (!damageEvents || damageEvents.length === 0) {
        damageData.innerHTML = '<p style="text-align: center; color: #718096;">No damage data available</p>';
        return;
    }
    
    let html = `
        <table class="data-table">
            <thead>
                <tr>
                    <th>Timestamp</th>
                    <th>Victim</th>
                    <th>Attacker</th>
                    <th>Damage</th>
                    <th>Health</th>
                    <th>Hit Position</th>
                    <th>Fatal</th>
                </tr>
            </thead>
            <tbody>
    `;
    
    damageEvents.forEach(event => {
        const timestamp = new Date(event.timestamp * 1000).toLocaleTimeString();
        const healthChange = `${event.victim_health_before} → ${event.victim_health_after}`;
        const hitPos = `(${event.hit_position_x.toFixed(1)}, ${event.hit_position_y.toFixed(1)}, ${event.hit_position_z.toFixed(1)})`;
        const fatal = event.was_fatal ? '💀 Fatal' : '🩹 Non-fatal';
        
        html += `
            <tr>
                <td>${timestamp}</td>
                <td>Player ${event.victim_id}</td>
                <td>Player ${event.attacker_id}</td>
                <td>${event.damage_amount}</td>
                <td>${healthChange}</td>
                <td>${hitPos}</td>
                <td>${fatal}</td>
            </tr>
        `;
    });
    
    html += '</tbody></table>';
    damageData.innerHTML = html;
}

/**
 * Load and display shot heatmap
 */
async function loadHeatmap() {
    const heatmapContainer = document.getElementById('heatmapContainer');
    heatmapContainer.innerHTML = '<div class="loading"></div> Generating heatmap...';
    
    try {
        let url = `${API_BASE_URL}/heatmap`;
        if (currentPlayerFilter) {
            url += `?player_id=${currentPlayerFilter}`;
        }
        
        const response = await fetch(url);
        const data = await response.json();
        
        if (response.ok) {
            displayHeatmap(data.heatmap_data);
        } else {
            heatmapContainer.innerHTML = `<div class="error">Failed to load heatmap: ${data.error}</div>`;
        }
    } catch (error) {
        console.error('Heatmap loading failed:', error);
        heatmapContainer.innerHTML = '<div class="error">Failed to connect to API</div>';
    }
}

/**
 * Display simple text-based heatmap (can be enhanced with canvas/SVG)
 */
function displayHeatmap(heatmapData) {
    const heatmapContainer = document.getElementById('heatmapContainer');
    
    if (!heatmapData || heatmapData.length === 0) {
        heatmapContainer.innerHTML = '<p>No heatmap data available</p>';
        return;
    }
    
    // Simple text-based visualization for now
    const totalShots = heatmapData.length;
    const hits = heatmapData.filter(d => d.hit).length;
    const misses = totalShots - hits;
    
    let html = `
        <div style="text-align: center; padding: 20px;">
            <h3 style="color: #4a5568; margin-bottom: 20px;">Shot Pattern Analysis</h3>
            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px; max-width: 400px; margin: 0 auto;">
                <div style="padding: 20px; background: #e6fffa; border-radius: 10px; border: 2px solid #38b2ac;">
                    <div style="font-size: 2rem; color: #38b2ac;">🎯</div>
                    <div style="font-size: 1.5rem; font-weight: bold; color: #2d3748;">${hits}</div>
                    <div style="color: #718096;">Hits</div>
                </div>
                <div style="padding: 20px; background: #fef5e7; border-radius: 10px; border: 2px solid #ed8936;">
                    <div style="font-size: 2rem; color: #ed8936;">❌</div>
                    <div style="font-size: 1.5rem; font-weight: bold; color: #2d3748;">${misses}</div>
                    <div style="color: #718096;">Misses</div>
                </div>
            </div>
            <div style="margin-top: 20px; color: #718096;">
                <p>Accuracy: ${totalShots > 0 ? ((hits / totalShots) * 100).toFixed(1) : 0}%</p>
                <p>Total shots analyzed: ${totalShots}</p>
            </div>
            <div style="margin-top: 15px; font-size: 0.9rem; color: #a0aec0;">
                <em>Enhanced 3D heatmap visualization coming soon!</em>
            </div>
        </div>
    `;
    
    heatmapContainer.innerHTML = html;
}

/**
 * Switch between tabs
 */
function switchTab(tabName) {
    // Hide all tab contents
    const tabContents = document.querySelectorAll('.tab-content');
    tabContents.forEach(content => content.classList.remove('active'));
    
    // Remove active class from all tabs
    const tabs = document.querySelectorAll('.tab');
    tabs.forEach(tab => tab.classList.remove('active'));
    
    // Show selected tab content
    document.getElementById(tabName + 'Tab').classList.add('active');
    
    // Add active class to clicked tab
    event.target.classList.add('active');
}

/**
 * Show error message
 */
function showError(message) {
    const errorDiv = document.createElement('div');
    errorDiv.className = 'error';
    errorDiv.textContent = message;
    errorDiv.style.position = 'fixed';
    errorDiv.style.top = '20px';
    errorDiv.style.right = '20px';
    errorDiv.style.zIndex = '9999';
    errorDiv.style.minWidth = '300px';
    
    document.body.appendChild(errorDiv);
    
    setTimeout(() => {
        document.body.removeChild(errorDiv);
    }, 5000);
}

/**
 * Show success message
 */
function showSuccess(message) {
    const successDiv = document.createElement('div');
    successDiv.className = 'success';
    successDiv.textContent = message;
    successDiv.style.position = 'fixed';
    successDiv.style.top = '20px';
    successDiv.style.right = '20px';
    successDiv.style.zIndex = '9999';
    successDiv.style.minWidth = '300px';
    
    document.body.appendChild(successDiv);
    
    setTimeout(() => {
        document.body.removeChild(successDiv);
    }, 3000);
}

// Utility function to format timestamps
function formatTimestamp(timestamp) {
    return new Date(timestamp * 1000).toLocaleString();
}

// Utility function to format coordinates
function formatCoords(x, y, z) {
    return `(${x.toFixed(2)}, ${y.toFixed(2)}, ${z.toFixed(2)})`;
}

console.log('Dashboard JavaScript loaded successfully!');
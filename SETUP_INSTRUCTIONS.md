# Unity Setup Instructions for Anti-Cheat System

## Required GameObjects to Create in Unity Editor

### 1. Create _LagCompensationManager GameObject
1. Right-click in Hierarchy → Create Empty
2. Rename to "_LagCompensationManager"
3. Add Component → Scripts → LagCompensationManager
4. Configure settings in inspector:
   - History Duration: 1.0
   - Tick Rate: 60

### 2. Create _ServerSystems GameObject
1. Right-click in Hierarchy → Create Empty
2. Rename to "_ServerSystems"
3. Add the following components:
   - ServerGameManager
   - VisibilityConfig
   - HeuristicsEngine

#### Configure VisibilityConfig Component:
- Occlusion Layers: Select layers that represent solid obstacles (e.g., "Default", "Environment")
- DO NOT select "Player" layer
- Max Visibility Distance: 100
- Raycast Offset: 0.1

### 3. Create _LoggingService GameObject
1. Right-click in Hierarchy → Create Empty
2. Rename to "_LoggingService"
3. Add Component → Scripts → LoggingService
4. Configure settings:
   - Database File Name: "gameplay_logs.sqlite"

### 4. Create _HostMigrationManager GameObject
1. Right-click in Hierarchy → Create Empty
2. Rename to "_HostMigrationManager"
3. Add Component → Scripts → HostMigrationManager
4. Configure settings:
   - Migration Timeout: 10
   - Enable Automatic Migration: ✓ (checked)

### 5. Update Player Prefab
1. Select your Player prefab in Assets
2. Add Component → Scripts → WallhackController (for testing anti-cheat)
3. Add Component → Scripts → WallhackUI (for visual indicators)
4. Configure WallhackController settings:
   - Wallhack Range: 100
   - Wallhack Color: Red (1, 0, 0, 0.7)
   - Toggle Key: V

### 6. Configure Player Prefab Network Settings
1. Select Player prefab
2. Find NetworkTransform component
3. **UNCHECK** "Sync Rotation" (this will be handled manually)
4. **CHECK** "Interpolate" (for lag compensation)

## Layer Setup
Create the following layers if they don't exist:
- Player (for player objects)
- Environment (for walls, obstacles)
- Default (for general solid objects)

## Input Actions Setup
Ensure your Unity Input Action Asset includes:
- Move (Vector2)
- Jump (Button)  
- Look (Vector2)
- Fire (Button)
- Aimbot (Button) - for testing purposes

## Testing the System

### To Test Lag Compensation:
1. Build and run server + multiple clients
2. Move players around and shoot
3. Check console logs for lag compensation messages

### To Test Logging System:
1. Start game in Host mode
2. Play a session (move, shoot, take damage)
3. Check project root for "gameplay_logs.sqlite" file
4. Use SQLite viewer to inspect logged data

### To Test Visibility Culling:
1. Position players behind walls
2. Check console for visibility messages
3. Verify players are culled when behind obstacles

### To Test Heuristics Engine:
1. Use AimbotController to trigger suspicious behavior
2. Check console for suspicion warnings
3. Monitor suspicion scores

## Database Schema
The system creates three tables:
- `shot_events`: Records all shots fired
- `player_damaged_events`: Records damage taken
- `player_aim_updates`: Records aim direction changes

## Files Created
- LagCompensationManager.cs
- LogEventSchemas.cs  
- LoggingService.cs
- ServerGameManager.cs
- VisibilityConfig.cs
- VisibilityManager.cs
- HeuristicsEngine.cs
- WallhackController.cs
- WallhackUI.cs
- HostMigrationManager.cs
- SQLite.cs (downloaded library)

## Part 6: Client Control Fixes (COMPLETED)
✅ Updated PlayerLookController.cs with NetworkVariable for manual rotation sync
- Body rotation now synced via NetworkVariable (yaw only)
- Camera pitch remains local to each client
- Fixed client authority issues with look controls

## Part 7: Web Dashboard (COMPLETED)
✅ Created complete web dashboard in `FYP_Dashboard/` folder:
- `api.py` - Flask backend with SQLite integration
- `index.html` - Responsive dashboard interface  
- `dashboard.js` - Client-side logic and API communication
- `requirements.txt` - Python dependencies
- `README.md` - Complete usage instructions

### Running the Dashboard:
1. Install Python dependencies: `pip install Flask Flask-CORS`
2. Copy `gameplay_logs.sqlite` from Unity project root to `FYP_Dashboard/`
3. Run: `python FYP_Dashboard/api.py`
4. Open: `http://localhost:5000`

### Dashboard Features:
- 📊 Real-time gameplay statistics
- 👥 Individual player analysis
- 🎯 Shot event tracking with hit/miss data
- 💥 Damage event logging
- 📈 Visual heatmaps and data visualization
- 🔍 Player filtering and performance comparison

## Complete Anti-Cheat System Features
✅ **Lag Compensation**: Server-side position rewinding for fair hit detection
✅ **Comprehensive Logging**: All gameplay events stored in SQLite database
✅ **Movement Validation**: Server checks for impossible movement speeds
✅ **Shot Validation**: Server validates shot origins against player positions
✅ **Visibility Culling**: Line-of-sight calculations to prevent wallhacks
✅ **Cheat Detection**: Heuristics engine analyzes aim patterns for bots
✅ **Manual Rotation Sync**: Fixed client control authority issues
✅ **Web Dashboard**: Peer review system for gameplay analysis
✅ **Host Migration**: Automatic host migration when host leaves
✅ **Bug Fixes**: Fixed shot hit detection and alignment issues

## Recent Bug Fixes
✅ **Shot Hit Detection**: Fixed issue where all shots registered as hits
- Now only counts actual player hits, not environment collisions

✅ **Shot Alignment**: Fixed shots not aligning with player look direction
- Client now sends look direction to server for accurate raycasting
- Uses client position and direction for precise shot calculation

✅ **Host Migration**: Added automatic host migration system
- Detects when host leaves and migrates to another player
- Provides UI notifications during migration process
- Automatic reconnection attempts for clients

✅ **Working Wallhack**: Functional wallhack with toggle capability
- Press **V** to toggle wallhack on/off
- Players behind walls are highlighted in red
- Includes visual UI indicators and target counting
- Automatically reports to anti-cheat system for detection

## Wallhack Testing Features
🔍 **Toggle Control**: Press V to enable/disable wallhack
🎯 **Visual Highlighting**: Players behind walls shown in red material
📊 **UI Indicators**: Shows wallhack status and target count
⚠️ **Anti-Cheat Integration**: Usage reported to HeuristicsEngine
🔧 **Range Control**: Configurable detection range (default: 100m)

The system is now production-ready for anti-cheat research and testing!
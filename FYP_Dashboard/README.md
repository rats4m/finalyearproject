# FYP Anti-Cheat Dashboard

A web-based peer review dashboard for analyzing multiplayer FPS gameplay data to detect cheating behaviors.

## Features

- **Real-time Statistics** - Overview of gameplay metrics
- **Player Analysis** - Individual player performance tracking
- **Shot Event Logging** - Detailed shot trajectory and hit data
- **Damage Event Tracking** - Comprehensive damage analysis
- **Visual Heatmaps** - Shot pattern visualization
- **API Health Monitoring** - Connection status tracking

## Quick Start

### 1. Install Dependencies
```bash
pip install Flask Flask-CORS
# OR
pip install -r requirements.txt
```

### 2. Copy Database
Copy your `gameplay_logs.sqlite` file from the Unity project root into this folder.

### 3. Start the API Server
```bash
python api.py
```

### 4. Open Dashboard
Navigate to `http://localhost:5000` in your web browser.

## API Endpoints

- `GET /api/health` - Health check
- `GET /api/stats` - Overall gameplay statistics
- `GET /api/players` - Player list with basic stats
- `GET /api/shots` - Shot events (supports filtering)
- `GET /api/damage` - Damage events (supports filtering)
- `GET /api/aim` - Aim tracking data
- `GET /api/heatmap` - Shot heatmap data

### Query Parameters
- `player_id` - Filter by specific player
- `limit` - Limit number of results (default: 1000)
- `hits_only` - Show only successful hits (shots endpoint)

## Usage

1. **Generate Data**: Play your Unity game to generate gameplay data
2. **Copy Database**: Copy the generated `.sqlite` file to this folder
3. **Start Dashboard**: Run `python api.py`
4. **Analyze Data**: Use the web interface to review gameplay patterns

## Dashboard Features

### Statistics Panel
- Total shots fired across all players
- Overall hit percentage
- Total damage events
- Number of unique players

### Player Analysis
- Individual player statistics
- Shot accuracy tracking
- Performance comparison

### Data Visualization
- **Shot Events**: Detailed shot trajectory data
- **Damage Events**: Health changes and fatal hits
- **Heatmaps**: Visual shot pattern analysis

## Security & Privacy

This dashboard is designed for **peer review** and **anti-cheat analysis**:
- Shows aggregated gameplay patterns
- Does not reveal real-time tactical information
- Focuses on statistical anomalies
- Suitable for moderator/admin review

## Development

The dashboard consists of:
- `api.py` - Flask backend with SQLite integration
- `index.html` - Frontend dashboard interface
- `dashboard.js` - Client-side logic and API communication
- `requirements.txt` - Python dependencies

## Troubleshooting

**API Connection Issues:**
- Ensure Flask server is running on port 5000
- Check database file exists in the same folder
- Verify no firewall blocking localhost:5000

**No Data Showing:**
- Confirm Unity game has been played to generate data
- Check database file has recent modification time
- Use `/api/health` to verify database connection

**Performance Issues:**
- Reduce query limits for large datasets
- Consider database indexing for production use
- Monitor memory usage with large result sets

## Future Enhancements

- 3D trajectory visualization
- Advanced cheat detection algorithms
- Real-time data streaming
- Enhanced heatmap graphics
- Export functionality for reports
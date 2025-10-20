#!/usr/bin/env python3
"""
Flask API for FYP Anti-Cheat Dashboard
Serves gameplay data from SQLite database for peer review
"""

from flask import Flask, jsonify, request, send_from_directory
from flask_cors import CORS
import sqlite3
import json
import os
from datetime import datetime

app = Flask(__name__)
CORS(app)  # Enable CORS for all routes

# Configuration
DATABASE_FILE = 'gameplay_logs.sqlite'
DEFAULT_LIMIT = 1000

def get_db_connection():
    """Get database connection with error handling"""
    try:
        if not os.path.exists(DATABASE_FILE):
            return None
        conn = sqlite3.connect(DATABASE_FILE)
        conn.row_factory = sqlite3.Row  # This enables column access by name
        return conn
    except Exception as e:
        print(f"Database connection error: {e}")
        return None

@app.route('/')
def index():
    """Serve the main dashboard page"""
    return send_from_directory('.', 'index.html')

@app.route('/dashboard.js')
def dashboard_js():
    """Serve the dashboard JavaScript"""
    return send_from_directory('.', 'dashboard.js')

@app.route('/api/health')
def health_check():
    """API health check"""
    conn = get_db_connection()
    if conn:
        conn.close()
        return jsonify({
            'status': 'healthy',
            'database': 'connected',
            'timestamp': datetime.now().isoformat()
        })
    else:
        return jsonify({
            'status': 'unhealthy',
            'database': 'disconnected',
            'timestamp': datetime.now().isoformat()
        }), 500

@app.route('/api/stats')
def get_stats():
    """Get overall gameplay statistics"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get counts from each table
        stats = {}
        
        # Shot events count
        cursor.execute("SELECT COUNT(*) as count FROM shot_events")
        stats['total_shots'] = cursor.fetchone()['count']
        
        # Damage events count
        cursor.execute("SELECT COUNT(*) as count FROM player_damaged_events")
        stats['total_damage_events'] = cursor.fetchone()['count']
        
        # Aim updates count
        cursor.execute("SELECT COUNT(*) as count FROM player_aim_updates")
        stats['total_aim_updates'] = cursor.fetchone()['count']
        
        # Unique players
        cursor.execute("SELECT COUNT(DISTINCT shooter_id) as count FROM shot_events")
        stats['unique_players'] = cursor.fetchone()['count']
        
        # Hit percentage
        cursor.execute("SELECT COUNT(*) as hits FROM shot_events WHERE hit = 1")
        hits = cursor.fetchone()['hits']
        stats['hit_percentage'] = round((hits / stats['total_shots']) * 100, 2) if stats['total_shots'] > 0 else 0
        
        conn.close()
        return jsonify(stats)
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Stats query failed: {str(e)}'}), 500

@app.route('/api/shots')
def get_shots():
    """Get shot events with optional filtering"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get query parameters
        limit = request.args.get('limit', DEFAULT_LIMIT, type=int)
        player_id = request.args.get('player_id', type=int)
        hits_only = request.args.get('hits_only', 'false').lower() == 'true'
        
        # Build query
        query = "SELECT * FROM shot_events WHERE 1=1"
        params = []
        
        if player_id:
            query += " AND shooter_id = ?"
            params.append(player_id)
            
        if hits_only:
            query += " AND hit = 1"
        
        query += " ORDER BY timestamp DESC LIMIT ?"
        params.append(limit)
        
        cursor.execute(query, params)
        shots = [dict(row) for row in cursor.fetchall()]
        
        conn.close()
        return jsonify({
            'shots': shots,
            'count': len(shots)
        })
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Shots query failed: {str(e)}'}), 500

@app.route('/api/damage')
def get_damage():
    """Get damage events with optional filtering"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get query parameters
        limit = request.args.get('limit', DEFAULT_LIMIT, type=int)
        player_id = request.args.get('player_id', type=int)
        
        # Build query
        query = "SELECT * FROM player_damaged_events WHERE 1=1"
        params = []
        
        if player_id:
            query += " AND (victim_id = ? OR attacker_id = ?)"
            params.extend([player_id, player_id])
        
        query += " ORDER BY timestamp DESC LIMIT ?"
        params.append(limit)
        
        cursor.execute(query, params)
        damage_events = [dict(row) for row in cursor.fetchall()]
        
        conn.close()
        return jsonify({
            'damage_events': damage_events,
            'count': len(damage_events)
        })
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Damage query failed: {str(e)}'}), 500

@app.route('/api/aim')
def get_aim_data():
    """Get aim tracking data for heatmap generation"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get query parameters
        limit = request.args.get('limit', 5000, type=int)  # Higher default for heatmap
        player_id = request.args.get('player_id', type=int)
        
        # Build query
        query = "SELECT player_id, yaw, pitch, timestamp FROM player_aim_updates WHERE 1=1"
        params = []
        
        if player_id:
            query += " AND player_id = ?"
            params.append(player_id)
        
        query += " ORDER BY timestamp DESC LIMIT ?"
        params.append(limit)
        
        cursor.execute(query, params)
        aim_data = [dict(row) for row in cursor.fetchall()]
        
        conn.close()
        return jsonify({
            'aim_data': aim_data,
            'count': len(aim_data)
        })
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Aim data query failed: {str(e)}'}), 500

@app.route('/api/heatmap')
def get_heatmap_data():
    """Get shot heatmap data for visualization"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get query parameters
        player_id = request.args.get('player_id', type=int)
        
        # Build query for shot origins and hits
        query = """
        SELECT 
            origin_x, origin_y, origin_z,
            hit_x, hit_y, hit_z,
            hit,
            shooter_id
        FROM shot_events 
        WHERE 1=1
        """
        params = []
        
        if player_id:
            query += " AND shooter_id = ?"
            params.append(player_id)
            
        query += " ORDER BY timestamp DESC LIMIT 2000"
        
        cursor.execute(query, params)
        heatmap_data = [dict(row) for row in cursor.fetchall()]
        
        conn.close()
        return jsonify({
            'heatmap_data': heatmap_data,
            'count': len(heatmap_data)
        })
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Heatmap query failed: {str(e)}'}), 500

@app.route('/api/players')
def get_players():
    """Get list of unique players from the database"""
    conn = get_db_connection()
    if not conn:
        return jsonify({'error': 'Database connection failed'}), 500
    
    try:
        cursor = conn.cursor()
        
        # Get unique players with basic stats
        query = """
        SELECT 
            shooter_id as player_id,
            COUNT(*) as shots_fired,
            SUM(CASE WHEN hit = 1 THEN 1 ELSE 0 END) as hits,
            ROUND(AVG(CASE WHEN hit = 1 THEN 1.0 ELSE 0.0 END) * 100, 2) as hit_percentage
        FROM shot_events 
        GROUP BY shooter_id
        ORDER BY shots_fired DESC
        """
        
        cursor.execute(query)
        players = [dict(row) for row in cursor.fetchall()]
        
        conn.close()
        return jsonify({
            'players': players,
            'count': len(players)
        })
        
    except Exception as e:
        conn.close()
        return jsonify({'error': f'Players query failed: {str(e)}'}), 500

if __name__ == '__main__':
    print("Starting FYP Anti-Cheat Dashboard API...")
    print(f"Looking for database: {DATABASE_FILE}")
    
    if os.path.exists(DATABASE_FILE):
        print("✅ Database file found")
    else:
        print("❌ Database file not found - run Unity game first to generate data")
    
    print("Dashboard will be available at: http://localhost:5000")
    print("API endpoints:")
    print("  - /api/health - Health check")
    print("  - /api/stats - Overall statistics")
    print("  - /api/shots - Shot events")
    print("  - /api/damage - Damage events")
    print("  - /api/aim - Aim tracking data")
    print("  - /api/heatmap - Shot heatmap data")
    print("  - /api/players - Player list")
    
    app.run(debug=True, host='0.0.0.0', port=5000)
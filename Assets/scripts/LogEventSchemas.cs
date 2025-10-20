using SQLite;
using System;

/// <summary>
/// Database schema for shot events including origin, direction, and hit data.
/// </summary>
[Table("shot_events")]
public class ShotEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    [Column("timestamp")]
    public float Timestamp { get; set; }
    
    [Column("shooter_id")]
    public ulong ShooterId { get; set; }
    
    [Column("origin_x")]
    public float OriginX { get; set; }
    
    [Column("origin_y")]
    public float OriginY { get; set; }
    
    [Column("origin_z")]
    public float OriginZ { get; set; }
    
    [Column("direction_x")]
    public float DirectionX { get; set; }
    
    [Column("direction_y")]
    public float DirectionY { get; set; }
    
    [Column("direction_z")]
    public float DirectionZ { get; set; }
    
    [Column("hit")]
    public bool Hit { get; set; }
    
    [Column("hit_player_id")]
    public ulong? HitPlayerId { get; set; }
    
    [Column("hit_x")]
    public float? HitX { get; set; }
    
    [Column("hit_y")]
    public float? HitY { get; set; }
    
    [Column("hit_z")]
    public float? HitZ { get; set; }
}

/// <summary>
/// Database schema for player damage events including health states and hit position.
/// </summary>
[Table("player_damaged_events")]
public class PlayerDamagedEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    [Column("timestamp")]
    public float Timestamp { get; set; }
    
    [Column("victim_id")]
    public ulong VictimId { get; set; }
    
    [Column("attacker_id")]
    public ulong AttackerId { get; set; }
    
    [Column("damage_amount")]
    public int DamageAmount { get; set; }
    
    [Column("victim_health_before")]
    public int VictimHealthBefore { get; set; }
    
    [Column("victim_health_after")]
    public int VictimHealthAfter { get; set; }
    
    [Column("hit_position_x")]
    public float HitPositionX { get; set; }
    
    [Column("hit_position_y")]
    public float HitPositionY { get; set; }
    
    [Column("hit_position_z")]
    public float HitPositionZ { get; set; }
    
    [Column("was_fatal")]
    public bool WasFatal { get; set; }
}

/// <summary>
/// Database schema for player aim tracking including position and rotation data.
/// </summary>
[Table("player_aim_updates")]
public class PlayerAimUpdateEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    [Column("timestamp")]
    public float Timestamp { get; set; }
    
    [Column("player_id")]
    public ulong PlayerId { get; set; }
    
    [Column("yaw")]
    public float Yaw { get; set; }
    
    [Column("pitch")]
    public float Pitch { get; set; }
    
    [Column("position_x")]
    public float PositionX { get; set; }
    
    [Column("position_y")]
    public float PositionY { get; set; }
    
    [Column("position_z")]
    public float PositionZ { get; set; }
}
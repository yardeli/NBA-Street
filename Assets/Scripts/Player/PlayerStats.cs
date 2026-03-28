using UnityEngine;

/// <summary>
/// ScriptableObject holding a player's attributes.
/// Create via Assets > Create > Street Hoops > Player Stats.
/// </summary>
[CreateAssetMenu(fileName = "NewPlayerStats", menuName = "Street Hoops/Player Stats")]
public class PlayerStats : ScriptableObject
{
    [Header("Identity")]
    public string playerName = "Baller";
    public int jerseyNumber = 0;

    [Header("Core Stats (1-10)")]
    [Range(1, 10)] public float speed = 5f;
    [Range(1, 10)] public float handling = 5f;     // dribble trick success & steal resistance
    [Range(1, 10)] public float shooting = 5f;      // shot accuracy from range
    [Range(1, 10)] public float dunking = 5f;       // dunk animations & success near rim
    [Range(1, 10)] public float blocking = 5f;      // block reach & timing window
    [Range(1, 10)] public float stealing = 5f;      // steal success rate
    [Range(1, 10)] public float trickiness = 5f;    // trick move variety & speed

    [Header("Physical")]
    public float playerHeight = 1.9f;               // affects reach, block range, shot contest
    public PlayerBuild playerBuild = PlayerBuild.Medium;

    [Header("Appearance (placeholder colors)")]
    public Color primaryColor = Color.white;
    public Color secondaryColor = Color.gray;

    /// <summary>
    /// Overall rating computed from all stats.
    /// </summary>
    public float Overall => (speed + handling + shooting + dunking + blocking + stealing + trickiness) / 7f;

    /// <summary>
    /// Movement speed multiplier based on stats and build.
    /// </summary>
    public float MoveSpeedMultiplier
    {
        get
        {
            float buildMod = playerBuild switch
            {
                PlayerBuild.Light => 1.15f,
                PlayerBuild.Heavy => 0.85f,
                _ => 1f
            };
            return (speed / 10f) * buildMod;
        }
    }

    /// <summary>
    /// How resistant to steals this player is (0-1).
    /// </summary>
    public float StealResistance => handling / 10f;

    /// <summary>
    /// Shot accuracy modifier (0-1).
    /// </summary>
    public float ShotAccuracy => shooting / 10f;
}

public enum PlayerBuild
{
    Light,
    Medium,
    Heavy
}

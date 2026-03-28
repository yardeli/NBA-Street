using UnityEngine;

/// <summary>
/// ScriptableObject defining a single trick move.
/// Create via Assets > Create > Street Hoops > Trick Definition.
/// </summary>
[CreateAssetMenu(fileName = "NewTrick", menuName = "Street Hoops/Trick Definition")]
public class TrickDefinition : ScriptableObject
{
    [Header("Identity")]
    public string trickName = "Crossover";
    public TrickType trickType = TrickType.Dribble;

    [Header("Input")]
    public TrickInput inputCombo = TrickInput.TapTrick;
    public Vector3 directionRequired = Vector3.zero; // zero = any direction

    [Header("Points & Timing")]
    public int trickPoints = 500;
    public float duration = 0.5f;
    public float cooldownTime = 0.3f;

    [Header("Counter")]
    public bool canBeCountered = true;
    public float counterWindow = 0.3f; // seconds where a defender can counter

    [Header("Requirements")]
    [Range(0, 10)] public float minHandlingRequired = 1f;

    [Header("Display")]
    public string displayName = "CROSSOVER";
    public Color displayColor = Color.yellow;
}

public enum TrickType
{
    Dribble,
    Dunk,
    Pass,
    Special
}

public enum TrickInput
{
    TapTrick,           // Q alone
    TurboTrick,         // Shift + Q
    TurboTrickLeft,     // Shift + Q + A
    TurboTrickRight,    // Shift + Q + D
    TurboTrickForward,  // Shift + Q + W
    TurboTrickBack,     // Shift + Q + S
    SpecialInput        // custom combo
}

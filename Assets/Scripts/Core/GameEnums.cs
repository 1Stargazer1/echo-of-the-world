/// <summary>
/// Central file for game-wide enumerations shared across multiple systems.
/// </summary>

public enum EndingType
{
    Base,   // Final boss defeated
    True,   // Base + NPC quest + key item + Dream Nail
    Secret  // True + 100 % completion + dream boss defeated
}

public enum AbilityType
{
    DoubleJump,
    WallCling,
    Dash,
    DreamNail,
    SpellFire,
    SpellIce,
    Swim,
    ShadowDash,
    IsmasTear
}

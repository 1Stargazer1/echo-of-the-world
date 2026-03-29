using UnityEngine;

public enum DamageType
{
    Physical,
    Fire,
    Void,
    Blessed,
    Fall
}

/// <summary>
/// Data carrier for all damage events in the game.
/// Passed from attack sources to IDamageable targets.
/// </summary>
[System.Serializable]
public struct DamageInfo
{
    public int damage;
    public Vector2 knockbackDirection;
    public float knockbackForce;
    public DamageType type;

    /// <summary>If true, damage ignores i-frames (e.g. hazards, void).</summary>
    public bool bypassInvincibility;

    /// <summary>ID of the source for deduplication and logging.</summary>
    public string sourceID;

    public DamageInfo(int damage, Vector2 knockbackDirection, float knockbackForce = 5f,
        DamageType type = DamageType.Physical, bool bypassInvincibility = false, string sourceID = "")
    {
        this.damage = damage;
        this.knockbackDirection = knockbackDirection;
        this.knockbackForce = knockbackForce;
        this.type = type;
        this.bypassInvincibility = bypassInvincibility;
        this.sourceID = sourceID;
    }

    /// <summary>Convenience: create a damage event with no knockback.</summary>
    public static DamageInfo Simple(int damage, DamageType type = DamageType.Physical)
        => new DamageInfo(damage, Vector2.zero, 0f, type);
}

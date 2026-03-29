using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyData", menuName = "Metroidvania/Enemy Data", order = 0)]
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    public string enemyID;
    public string displayName;
    [TextArea(2, 5)]
    public string description;

    [Header("Health & Damage")]
    public int maxHealth = 30;
    public int contactDamage = 10;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float chaseSpeed = 4f;

    [Header("Detection")]
    public float detectionRange = 8f;
    public float attackRange = 1.5f;

    [Header("Drops")]
    public int geoDropMin = 1;
    public int geoDropMax = 5;
    public int soulDrop = 11;

    [Header("Combat")]
    public float staggerThreshold = 20f;
    public float staggerDuration = 1.5f;
    public float attackCooldown = 1.5f;

    [Header("Capabilities")]
    public bool canFly;
    public bool canBurrow;

    [Header("Bestiary")]
    public Sprite icon;

    [Header("Audio")]
    public AudioClip alertSound;
    public AudioClip attackSound;
    public AudioClip deathSound;
}

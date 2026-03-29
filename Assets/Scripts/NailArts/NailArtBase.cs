using UnityEngine;
using Player;

/// <summary>
/// Abstract base for nail arts — charged melee attacks with unique patterns.
/// Subclasses implement the Execute() coroutine.
/// </summary>
public abstract class NailArtBase : MonoBehaviour
{
    [SerializeField] protected int damageMultiplier = 3;
    [SerializeField] protected AudioClip releaseSound;

    protected PlayerData Data;

    protected virtual void Awake()
    {
        Data = GetComponentInParent<PlayerData>();
    }

    public abstract System.Collections.IEnumerator Execute(int baseDamage);
}

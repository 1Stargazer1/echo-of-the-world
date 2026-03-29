using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Singleton manager that spawns pooled <see cref="FloatingText"/> labels above world positions.
/// Use <see cref="ShowDamage"/>, <see cref="ShowHeal"/>, and <see cref="ShowSoulGain"/> as the primary API.
/// </summary>
/// <remarks>
/// The pool pre-warms 10 instances on Awake. The <see cref="FloatingText"/> prefab must be a UI prefab
/// that lives on a Screen Space canvas; this manager parents all instances to itself.
/// </remarks>
public class DamageNumberManager : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────────────────

    [SerializeField] private FloatingText floatingTextPrefab;

    // ── Singleton ────────────────────────────────────────────────────────────

    private static DamageNumberManager _instance;
    public  static DamageNumberManager Instance => _instance;

    // ── Pool ─────────────────────────────────────────────────────────────────

    private ObjectPool<FloatingText> _pool;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        const int prewarm = 10;

        _pool = new ObjectPool<FloatingText>(
            createFunc:      CreateText,
            actionOnGet:     t => t.gameObject.SetActive(true),
            actionOnRelease: t => t.gameObject.SetActive(false),
            actionOnDestroy: t => { if (t) Destroy(t.gameObject); },
            collectionCheck: false,
            defaultCapacity: prewarm,
            maxSize: 40
        );

        // Pre-warm the pool so the first burst of numbers has no allocation spike.
        var warm = new FloatingText[prewarm];
        for (int i = 0; i < prewarm; i++) warm[i] = _pool.Get();
        for (int i = 0; i < prewarm; i++) _pool.Release(warm[i]);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Show a white damage number at <paramref name="worldPos"/>.</summary>
    public void ShowDamage(int amount, Vector3 worldPos)
    {
        Spawn(amount.ToString(), Color.white, worldPos);
    }

    /// <summary>Show a green healing number (with "+" prefix) at <paramref name="worldPos"/>.</summary>
    public void ShowHeal(int amount, Vector3 worldPos)
    {
        Spawn($"+{amount}", new Color(0.30f, 1.00f, 0.45f), worldPos);
    }

    /// <summary>Show a blue soul-gain number (with "+" prefix) at <paramref name="worldPos"/>.</summary>
    public void ShowSoulGain(int amount, Vector3 worldPos)
    {
        Spawn($"+{amount}", new Color(0.35f, 0.70f, 1.00f), worldPos);
    }

    // ── Internal helpers ─────────────────────────────────────────────────────

    private void Spawn(string content, Color color, Vector3 worldPos)
    {
        FloatingText text = _pool.Get();
        if (text == null) return;
        text.Animate(content, color, worldPos);
    }

    private FloatingText CreateText()
    {
        FloatingText text = Instantiate(floatingTextPrefab, transform);
        text.SetPool(_pool);
        text.gameObject.SetActive(false);
        return text;
    }
}

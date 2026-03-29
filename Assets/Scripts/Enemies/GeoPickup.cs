using System.Collections;
using UnityEngine;
using EchoOfTheWorld.Progression;
/// bounces once on landing, then sits still until collected by the player or the
/// auto-despawn timer (45 s) fires.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class GeoPickup : MonoBehaviour
{
    [SerializeField] private AudioClip collectSound;
    [SerializeField] private AudioClip bounceSound;
    [SerializeField] private LayerMask groundLayer;

    private int   amount;
    private bool  hasBounced;
    private bool  collected;
    private const float DespawnTime  = 45f;
    private const float BounceForce  = 2.5f;
    private Rigidbody2D rb;
    private Collider2D  col;

    // ──────────────────────────────────────────────────────────── Init

    /// <summary>
    /// Called by EnemyBase.DropGeo immediately after instantiation.
    /// The scatter impulse is applied by EnemyBase; this method just stores the value.
    /// </summary>
    public void Initialize(int geoAmount)
    {
        // Apply New Game+ geo scaling
        float geoMult = Endgame.NewGamePlusManager.Instance != null
            ? Endgame.NewGamePlusManager.Instance.GeoMultiplier
            : 1f;
        amount = Mathf.RoundToInt(geoAmount * geoMult);
    }

    // ──────────────────────────────────────────────────────────── Lifecycle

    private void Awake()
    {
        rb  = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        // Trigger for player collection, physics collider for ground bounce
        col.isTrigger = false;
    }

    private void Start()
    {
        StartCoroutine(AutoDespawn());
    }

    // ──────────────────────────────────────────────────────────── Physics

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collected) return;

        // Ground bounce — one time only
        if (!hasBounced && ((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            hasBounced = true;

            if (bounceSound != null)
                AudioSource.PlayClipAtPoint(bounceSound, transform.position, 0.4f);

            // Small upward bounce, reduce horizontal
            Vector2 v = rb.velocity;
            rb.velocity = new Vector2(v.x * 0.3f, Mathf.Abs(v.y) * BounceForce * 0.25f);
            return;
        }

        // After the bounce the coin should come to rest; freeze on next ground contact
        if (hasBounced && ((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            rb.velocity        = Vector2.zero;
            rb.bodyType        = RigidbodyType2D.Kinematic;
            rb.gravityScale    = 0f;

            // Switch to a trigger so the player can collect it without physics interaction
            col.isTrigger = true;
        }
    }

    // ──────────────────────────────────────────────────────────── Collection

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (!other.CompareTag("Player")) return;

        Collect();
    }

    private void Collect()
    {
        if (collected) return;
        collected = true;

        GeoManager.Instance?.AddGeo(amount);

        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        Destroy(gameObject);
    }

    // ──────────────────────────────────────────────────────────── Auto-despawn

    private IEnumerator AutoDespawn()
    {
        yield return new WaitForSeconds(DespawnTime);
        if (!collected)
            Destroy(gameObject);
    }
}

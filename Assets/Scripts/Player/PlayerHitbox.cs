using System;
using UnityEngine;

/// <summary>
/// The player's tiny bullet-hell hitbox. Bullets test against it with <see cref="Overlaps"/>.
/// Its size and the safe time after a hit come from <see cref="PlayerStats"/>.
/// After a hit the player is invulnerable for a short real-time window and blinks.
/// </summary>
[RequireComponent(typeof(PlayerStats))]
public class PlayerHitbox : MonoBehaviour
{
    public static PlayerHitbox Instance { get; private set; }

    [Tooltip("Sprite to blink while invulnerable. Defaults to the one on this object.")]
    [SerializeField] SpriteRenderer blinkRenderer;
    [SerializeField, Min(1f)] float blinkRate = 12f;

    /// <summary>Raised on every hit that lands.</summary>
    public event Action Hit;

    PlayerStats stats;
    float invulnerableUntil;

    PlayerStats Stats => stats != null ? stats : stats = GetComponent<PlayerStats>();
    bool IsInvulnerable => Time.unscaledTime < invulnerableUntil;
    float Radius => Stats.Get(PlayerStat.HitboxRadius);

    void Awake()
    {
        if (blinkRenderer == null) blinkRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable() => Instance = this;

    void OnDisable()
    {
        if (Instance == this) Instance = null;
        if (blinkRenderer != null) blinkRenderer.enabled = true;
    }

    /// <summary>True if a circle at <paramref name="point"/> touches the hitbox.</summary>
    public bool Overlaps(Vector2 point, float otherRadius)
    {
        float r = Radius + otherRadius;
        return ((Vector2)transform.position - point).sqrMagnitude <= r * r;
    }

    /// <summary>Apply a hit. Returns false (and the bullet should pass through) while invulnerable.</summary>
    public bool TakeHit()
    {
        if (IsInvulnerable) return false;

        invulnerableUntil = Time.unscaledTime + Stats.Get(PlayerStat.SafeSecondsAfterHit);
        Hit?.Invoke();
        return true;
    }

    void Update()
    {
        if (blinkRenderer == null) return;
        blinkRenderer.enabled = !IsInvulnerable || Mathf.Repeat(Time.unscaledTime * blinkRate, 1f) < 0.5f;
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, Radius);
    }
}

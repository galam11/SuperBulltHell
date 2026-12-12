using System;
using UnityEngine;

/// <summary>
/// Hit points on top of <see cref="PlayerHitbox"/> (which handles hits and i-frames).
/// Raises <see cref="Died"/> at 0 HP. Can be made invincible during transitions.
/// </summary>
[RequireComponent(typeof(PlayerHitbox))]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] PlayerSettings settings;

    public int Hp { get; private set; }
    public int MaxHp => settings != null ? settings.maxHp : 1;
    public bool IsDead => Hp <= 0;
    /// <summary>Ignore hits (floor transitions, cutscenes).</summary>
    public bool Invincible { get; set; }

    /// <summary>Raised when HP changes. Argument is the new HP.</summary>
    public event Action<int> Changed;
    public event Action Died;

    PlayerHitbox hitbox;

    void Awake()
    {
        hitbox = GetComponent<PlayerHitbox>();
        Hp = MaxHp;
    }

    void OnEnable() => hitbox.Hit += OnHit;
    void OnDisable() => hitbox.Hit -= OnHit;

    /// <summary>Back to full HP.</summary>
    public void Restore()
    {
        Hp = MaxHp;
        Changed?.Invoke(Hp);
    }

    void OnHit(int _)
    {
        if (Invincible || IsDead) return;
        Hp--;
        Changed?.Invoke(Hp);
        if (IsDead) Died?.Invoke();
    }
}

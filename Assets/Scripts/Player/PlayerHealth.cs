using System;
using UnityEngine;

/// <summary>
/// Hit points and armor on top of <see cref="PlayerHitbox"/> (which handles hits and i-frames). A hit takes an armor plate
/// if there is one, else 1 HP. Raises <see cref="Died"/> at 0 HP. Can be made invincible during transitions.
/// </summary>
[RequireComponent(typeof(PlayerHitbox), typeof(PlayerStats))]
public class PlayerHealth : MonoBehaviour
{
    public int Hp { get; private set; }
    /// <summary>Hits that will not cost HP. Kept between floors, gone in a new run.</summary>
    public int Armor { get; private set; }
    public int MaxHp => Mathf.RoundToInt(Stats.Get(PlayerStat.MaxHp));
    public int MaxArmor => Stats.MaxArmor;
    public bool IsDead => Hp <= 0;
    /// <summary>Ignore hits (floor transitions, cutscenes).</summary>
    public bool Invincible { get; set; }

    /// <summary>Raised when HP changes. Argument is the new HP.</summary>
    public event Action<int> Changed;
    public event Action Died;
    public event Action LostHp;
    public event Action ArmorBroke;

    PlayerHitbox hitbox;
    PlayerStats stats;
    int knownMaxHp;

    PlayerStats Stats => stats != null ? stats : stats = GetComponent<PlayerStats>();

    void Awake()
    {
        hitbox = GetComponent<PlayerHitbox>();
        Hp = knownMaxHp = MaxHp;
    }

    void OnEnable() => hitbox.Hit += OnHit;
    void OnDisable() => hitbox.Hit -= OnHit;

    /// <summary>An item that raises max HP also fills what it added; one that ends only takes what is over the max.</summary>
    void Update()
    {
        int max = MaxHp;
        if (max == knownMaxHp) return;
        int gained = Mathf.Max(0, max - knownMaxHp);
        knownMaxHp = max;
        if (!IsDead) SetHp(Hp + gained);
    }

    /// <summary>Back to full HP.</summary>
    public void Restore()
    {
        knownMaxHp = MaxHp;
        SetHp(MaxHp);
    }

    /// <summary>Start of a run: full HP, no armor.</summary>
    public void ResetForRun()
    {
        Armor = 0;
        Restore();
    }

    public void Heal(int hp)
    {
        if (!IsDead) SetHp(Hp + hp);
    }

    public void AddArmor(int plates) => Armor = Mathf.Clamp(Armor + plates, 0, MaxArmor);

    void SetHp(int hp)
    {
        Hp = Mathf.Clamp(hp, 0, MaxHp);
        Changed?.Invoke(Hp);
    }

    void OnHit(int _)
    {
        if (Invincible || IsDead) return;
        if (Armor > 0)
        {
            Armor--;
            ArmorBroke?.Invoke();
            return;
        }
        SetHp(Hp - 1);
        LostHp?.Invoke();
        if (IsDead) Died?.Invoke();
    }
}

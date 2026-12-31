using System;
using UnityEngine;

/// <summary>A boss's body: hit points, a flash when shot, and it hurts to touch. What it does is up to <see cref="BossPart"/>.</summary>
public class Boss : ShotTarget
{
    public static event Action<Boss> Appeared;
    public static event Action<Boss> WasShot;
    public static event Action<Boss> Died;

    [SerializeField] SpriteRenderer body;
    [SerializeField] Color hitColor = Color.white;
    [SerializeField, Min(0.01f)] float hitFlashSeconds = 0.08f;

    Color normalColor;
    float flashUntil;

    public string Title { get; private set; }
    public int Hp { get; private set; }
    public int MaxHp { get; private set; }
    public bool IsDead => Hp <= 0;
    public float HpPercent => 100f * Hp / MaxHp;

    void Awake() => normalColor = body.color;

    public void Init(string title, int hitPoints)
    {
        Title = title;
        Hp = MaxHp = hitPoints;
        Appeared?.Invoke(this);
    }

    public override void TakeShot(Vector2 velocity)
    {
        if (IsDead) return;
        Hp--;
        flashUntil = Time.unscaledTime + hitFlashSeconds;
        (IsDead ? Died : WasShot)?.Invoke(this);
    }

    void Update()
    {
        body.color = Time.unscaledTime < flashUntil ? hitColor : normalColor;
        var player = PlayerHitbox.Instance;
        if (!IsDead && player != null && player.Overlaps(transform.position, Radius)) player.TakeHit();
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Appeared = WasShot = Died = null;
}

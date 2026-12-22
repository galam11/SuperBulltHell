using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A small thing that blocks nothing and gets thrown around: it rides its desk, flies off when the desk is hit or breaks, and
/// slides away when something pushes it (<see cref="LooseItemPusher"/>). Moves on game time.
/// </summary>
public class LooseItem : MonoBehaviour
{
    const float RestSpeed = 0.05f;

    public static readonly List<LooseItem> All = new();

    [Tooltip("Size for pushes and for keeping items apart, in world units.")]
    [SerializeField, Min(0.02f)] float radius = 0.15f;
    [Tooltip("How easily it moves: paper above 1, a heavy screen below 1.")]
    [SerializeField, Min(0f)] float lightness = 1f;
    [Tooltip("How fast it slows down while sliding.")]
    [SerializeField, Min(0.1f)] float drag = 4f;
    [Tooltip("Turning speed while it moves, in degrees per world unit.")]
    [SerializeField, Min(0f)] float turnPerUnit = 220f;
    [SerializeField, Min(0.1f)] float maxSpeed = 9f;

    [Header("On a desk")]
    [Tooltip("Chance to stay on the desk when it is hit. A broken desk throws everything.")]
    [SerializeField, Range(0f, 1f)] float holdOnChance = 0.4f;
    [SerializeField] Vector2 throwSpeed = new(3f, 5.5f);
    [Tooltip("Sideways randomness of the throw.")]
    [SerializeField, Min(0f)] float throwScatter = 1.8f;
    [SerializeField, Min(0.01f)] float airSeconds = 0.35f;
    [Tooltip("How much bigger it looks at the top of its flight.")]
    [SerializeField, Min(0f)] float airGrowth = 0.35f;
    [SerializeField, Range(0f, 1f)] float bounce = 0.4f;

    public float Radius => radius;
    /// <summary>Lies on the floor, so things passing by can push it.</summary>
    public bool IsOnFloor => desk == null && airLeft <= 0f;

    Desk desk;
    Vector2 deskOffset;
    Vector2 velocity;
    float turnDirection = 1f;
    float airLeft;
    Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    void OnEnable() => All.Add(this);

    void OnDisable()
    {
        All.Remove(this);
        LeaveDesk();
    }

    /// <summary>Lie on a desk (at the current position) and move with it.</summary>
    public void PlaceOn(Desk support)
    {
        LeaveDesk();
        desk = support;
        deskOffset = transform.position - support.transform.position;
        velocity = Vector2.zero;
        desk.Hit += OnDeskHit;
    }

    /// <summary>Slide along <paramref name="pushVelocity"/>, unless it already moves faster.</summary>
    public void Push(Vector2 pushVelocity)
    {
        var pushed = Vector2.ClampMagnitude(pushVelocity * lightness, maxSpeed);
        if (pushed.sqrMagnitude <= velocity.sqrMagnitude) return;
        velocity = pushed;
        turnDirection = Random.value < 0.5f ? -1f : 1f;
    }

    void OnDeskHit(Vector2 direction, bool broke)
    {
        if (!broke && Random.value < holdOnChance) return;
        var away = direction.normalized + (broke ? deskOffset.normalized : Vector2.zero);
        LeaveDesk();
        airLeft = airSeconds;
        Push(away * Random.Range(throwSpeed.x, throwSpeed.y) + Random.insideUnitCircle * throwScatter);
    }

    void LeaveDesk()
    {
        if (desk != null) desk.Hit -= OnDeskHit;
        desk = null;
    }

    void Update()
    {
        if (desk != null) return;
        float dt = Time.deltaTime;
        if (airLeft > 0f) Fly(dt);
        if (velocity.sqrMagnitude < RestSpeed * RestSpeed) return;

        Vector2 step = velocity * dt;
        MoveAxis(new Vector2(step.x, 0f), ref velocity.x);
        MoveAxis(new Vector2(0f, step.y), ref velocity.y);
        transform.Rotate(0f, 0f, turnDirection * turnPerUnit * step.magnitude);
        velocity *= Mathf.Exp(-drag * dt);
    }

    void LateUpdate()
    {
        if (desk != null) transform.position = desk.transform.position + (Vector3)deskOffset; // after the desk was shoved
    }

    void Fly(float dt)
    {
        airLeft -= dt;
        float height = airLeft > 0f ? Mathf.Sin(airLeft / airSeconds * Mathf.PI) : 0f;
        transform.localScale = baseScale * (1f + airGrowth * height);
        if (airLeft > 0f) return;
        var landedOn = Desk.FindOverlap(transform.position, 0f);
        if (landedOn != null) PlaceOn(landedOn);
    }

    void MoveAxis(Vector2 step, ref float speed)
    {
        Vector2 target = (Vector2)transform.position + step;
        if (IsBlocked(target) && !IsBlocked(transform.position)) speed *= -bounce;
        else transform.position = new Vector3(target.x, target.y, transform.position.z);
    }

    /// <summary>Walls and glass always stop it; desks only when it slides on the floor (it flies over them).</summary>
    bool IsBlocked(Vector2 p)
    {
        var grid = CurrentFloor.Grid;
        if (grid != null && grid.RectBlocked(new Rect(p - Vector2.one * radius, Vector2.one * (radius * 2f)))) return true;
        return airLeft <= 0f && Desk.FindOverlap(p, radius) != null;
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}

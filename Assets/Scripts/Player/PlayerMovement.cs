using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down player movement driven by the Input System "Player/Move" action.
/// Measures the player's actual speed every frame and exposes it to other systems.
/// The move speed itself comes from <see cref="PlayerStats"/>.
/// Moves on unscaled time so the player keeps full control while the world is slowed.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour
{
    /// <summary>The active player, so any object can find it without a reference.</summary>
    public static PlayerMovement Instance { get; private set; }

    [Header("Movement")]
    [Tooltip("Units/second^2. 0 = instant start and stop.")]
    [SerializeField, Min(0f)] float acceleration = 60f;

    [Header("Speed Measurement")]
    [Tooltip("Higher = reacts faster. 0 = raw per-frame value.")]
    [SerializeField, Min(0f)] float speedSmoothing = 20f;
    [SerializeField, Min(0f)] float movingThreshold = 0.05f;

    /// <summary>Measured speed in units per real second, so Time.timeScale does not change it.</summary>
    public float Speed { get; private set; }
    /// <summary>Speed / top speed, clamped to 0..1.</summary>
    public float NormalizedSpeed => Mathf.Clamp01(Speed / MaxSpeed);
    public bool IsMoving => Speed > movingThreshold;

    PlayerStats stats;
    InputAction moveAction;
    Vector2 moveVelocity;
    Vector2 measuredVelocity;
    Vector2 lastPosition;

    PlayerStats Stats => stats != null ? stats : stats = GetComponent<PlayerStats>();
    float MaxSpeed => Stats.Get(PlayerStat.MoveSpeed);

    void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        moveAction = InputSystem.actions?.FindAction("Player/Move", throwIfNotFound: false);

        if (moveAction == null)
            Debug.LogError("PlayerMovement: no \"Player/Move\" action in the project-wide actions.", this);
    }

    void OnEnable()
    {
        Instance = this;
        moveAction?.Enable();
        lastPosition = transform.position;
    }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
        moveVelocity = Vector2.zero;
        SetMeasured(Vector2.zero);
    }

    void Update()
    {
        // timeScale 0 means the game is paused: don't move or measure.
        if (Time.timeScale <= 0f) return;

        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;

        Move(dt);
        Measure(dt);
    }

    void Move(float dt)
    {
        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        input = Vector2.ClampMagnitude(input, 1f);
        Vector2 target = input * MaxSpeed;

        moveVelocity = acceleration > 0f
            ? Vector2.MoveTowards(moveVelocity, target, acceleration * dt)
            : target;

        transform.position += (Vector3)(moveVelocity * dt);
    }

    // Measures real displacement, so knockback, dashes or teleports also count.
    void Measure(float dt)
    {
        Vector2 position = transform.position;
        Vector2 raw = (position - lastPosition) / dt;
        lastPosition = position;

        Vector2 measured = speedSmoothing > 0f
            ? Vector2.Lerp(measuredVelocity, raw, 1f - Mathf.Exp(-speedSmoothing * dt))
            : raw;

        SetMeasured(measured);
    }

    void SetMeasured(Vector2 velocity)
    {
        measuredVelocity = velocity;
        Speed = velocity.magnitude;
    }
}

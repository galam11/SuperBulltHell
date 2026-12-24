using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down player movement driven by the Input System "Player/Move" action.
/// Measures the player's actual speed every frame and exposes it through <see cref="ISpeedSource"/>.
/// The move speed itself comes from <see cref="PlayerStats"/>.
/// Moves on unscaled time by default so the player keeps full control while the world is slowed.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour, ISpeedSource
{
    /// <summary>The active player, so any object can find it without a reference.</summary>
    public static PlayerMovement Instance { get; private set; }

    [Header("Movement")]
    [Tooltip("Units/second^2. 0 = instant start and stop.")]
    [SerializeField, Min(0f)] float acceleration = 60f;
    [Tooltip("Move on real time so the player is not slowed by Time.timeScale.")]
    [SerializeField] bool ignoreTimeScale = true;
    [Tooltip("Optional. If empty, uses the project-wide \"Player/Move\" action.")]
    [SerializeField] InputActionReference moveActionOverride;

    [Header("Speed Measurement")]
    [Tooltip("Higher = reacts faster. 0 = raw per-frame value.")]
    [SerializeField, Min(0f)] float speedSmoothing = 20f;
    [SerializeField, Min(0f)] float movingThreshold = 0.05f;
    [Tooltip("Minimum change in normalized speed before SpeedChanged fires.")]
    [SerializeField, Min(0f)] float changeEpsilon = 0.001f;

    public float Speed { get; private set; }
    public Vector2 Velocity { get; private set; }
    public float MaxSpeed => Stats.Get(PlayerStat.MoveSpeed);
    public float NormalizedSpeed => Mathf.Clamp01(Speed / MaxSpeed);
    public bool IsMoving => Speed > movingThreshold;
    public event Action<float> SpeedChanged;

    PlayerStats stats;
    InputAction moveAction;
    Vector2 moveVelocity;
    Vector2 lastPosition;
    float lastReportedNormalized = -1f;

    PlayerStats Stats => stats != null ? stats : stats = GetComponent<PlayerStats>();

    void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        moveAction = moveActionOverride != null
            ? moveActionOverride.action
            : InputSystem.actions?.FindAction("Player/Move", throwIfNotFound: false);

        if (moveAction == null)
            Debug.LogError("PlayerMovement: no Move action found. Assign one or set project-wide actions.", this);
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

        float dt = ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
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
            ? Vector2.Lerp(Velocity, raw, 1f - Mathf.Exp(-speedSmoothing * dt))
            : raw;

        SetMeasured(measured);
    }

    void SetMeasured(Vector2 velocity)
    {
        Velocity = velocity;
        Speed = velocity.magnitude;

        float normalized = NormalizedSpeed;
        if (Mathf.Abs(normalized - lastReportedNormalized) > changeEpsilon)
        {
            lastReportedNormalized = normalized;
            SpeedChanged?.Invoke(normalized);
        }
    }
}

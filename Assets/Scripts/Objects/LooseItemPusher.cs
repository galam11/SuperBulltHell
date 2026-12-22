using UnityEngine;

/// <summary>Pushes the <see cref="LooseItem"/>s lying on the floor away from whatever passes: zombies, the player and shots.</summary>
[DefaultExecutionOrder(60)] // after zombies and the player have moved this frame
public class LooseItemPusher : MonoBehaviour
{
    [Header("How much of the passer's speed an item gets")]
    [SerializeField, Min(0f)] float zombieStrength = 1.1f;
    [SerializeField, Min(0f)] float playerStrength = 0.9f;
    [SerializeField, Min(0f)] float shotStrength = 0.2f;
    [Tooltip("Extra reach of a shot, so a near miss moves paper too.")]
    [SerializeField, Min(0f)] float shotReach = 0.2f;
    [SerializeField, Min(0f)] float playerRadius = 0.22f;
    [Tooltip("How much items go sideways, out of the passer's way.")]
    [SerializeField, Min(0f)] float sideways = 0.8f;
    [Tooltip("A longer move in one frame is a teleport (new floor), not a step.")]
    [SerializeField, Min(0.1f)] float maxPlayerStep = 1f;

    Vector2 lastPlayerPosition;

    void OnEnable() => PlayerShot.Moved += OnShotMoved;
    void OnDisable() => PlayerShot.Moved -= OnShotMoved;

    void Update()
    {
        if (Time.timeScale <= 0f || LooseItem.All.Count == 0) return;

        var zombies = Zombie.All;
        for (int i = 0; i < zombies.Count; i++)
        {
            Vector2 p = zombies[i].transform.position;
            PushNear(p, p, zombies[i].Radius, zombies[i].Body.Velocity * zombieStrength);
        }

        var player = PlayerMovement.Instance;
        if (player == null) return;
        Vector2 now = player.transform.position, step = now - lastPlayerPosition;
        if (step.sqrMagnitude > 0f && step.magnitude < maxPlayerStep)
            PushNear(lastPlayerPosition, now, playerRadius, step / Mathf.Max(Time.unscaledDeltaTime, 1e-4f) * playerStrength);
        lastPlayerPosition = now;
    }

    void OnShotMoved(Vector2 from, Vector2 to, Vector2 velocity) => PushNear(from, to, shotReach, velocity * shotStrength);

    /// <summary>Push every item near the line the passer moved along this frame.</summary>
    void PushNear(Vector2 from, Vector2 to, float reach, Vector2 push)
    {
        float speed = push.magnitude;
        if (speed <= 0f) return;
        Vector2 line = to - from;
        float length2 = line.sqrMagnitude;
        var items = LooseItem.All;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            Vector2 p = item.transform.position;
            float along = length2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - from, line) / length2) : 0f;
            Vector2 away = p - (from + line * along);
            float distance = reach + item.Radius;
            if (away.sqrMagnitude > distance * distance || !item.IsOnFloor) continue;
            item.Push((push / speed + away.normalized * sideways).normalized * speed);
        }
    }
}

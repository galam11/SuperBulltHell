using UnityEngine;

/// <summary>
/// Walks the player along the current floor's validated safe path (showcase and testing).
/// Moving the transform counts as moving for the time mechanic, so the world runs while it walks.
/// It does not dodge: it trusts the BFS path.
/// </summary>
[DefaultExecutionOrder(-10)] // move before PlayerMovement measures speed
public class PathAutopilot : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] Transform player;
    [SerializeField, Min(0.1f)] float speed = 4.5f;

    public bool Active { get; set; }

    int index;

    void OnEnable()
    {
        if (level != null) level.Generated += OnGenerated;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= OnGenerated;
    }

    void OnGenerated(GeneratedFloor _) => index = 0;

    public void Toggle() => Active = !Active;

    void Update()
    {
        if (!Active || player == null || Time.timeScale <= 0f) return;
        var path = level != null ? level.Current?.SafePath : null;
        if (path == null || index >= path.Count) return;

        Vector2 p = player.position;
        Vector2 target = FloorGrid.Center(path[index]);
        Vector2 next = Vector2.MoveTowards(p, target, speed * Time.unscaledDeltaTime);
        player.position = new Vector3(next.x, next.y, player.position.z);
        if ((next - target).sqrMagnitude < 0.01f) index++;
    }
}

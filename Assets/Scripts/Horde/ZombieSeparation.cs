using System;
using UnityEngine;

/// <summary>
/// Keeps zombies from overlapping: any two zombies closer than <see cref="MinDistance"/> are pushed apart.
/// Uses a spatial hash (linked lists in flat arrays) so it is O(n) and allocation-free per frame.
/// </summary>
[DefaultExecutionOrder(20)] // after zombies moved and applied floor rules
public class ZombieSeparation : MonoBehaviour
{
    [Tooltip("Optional. If set, Min Distance comes from its body size + gap.")]
    [SerializeField] HordeSettings horde;
    [Tooltip("Center distance two zombies must keep (body width + gap).")]
    [SerializeField, Min(0.05f)] float minDistance = 0.6f;
    [Tooltip("Fraction of the overlap fixed per frame. 1 = instant.")]
    [SerializeField, Range(0.05f, 1f)] float stiffness = 0.6f;
    [Tooltip("Area covered by the hash, in world units. Follows the current floor (plus margin).")]
    [SerializeField] Rect area = new(-6f, -6f, 40f, 28f);
    [SerializeField, Min(0f)] float areaMargin = 8f;

    public float MinDistance
    {
        get => minDistance;
        set => minDistance = Mathf.Max(0.05f, value);
    }

    public Rect Area
    {
        get => area;
        set => area = value;
    }

    void Awake()
    {
        if (horde != null) minDistance = horde.PitchAcross;
    }

    void OnEnable() => CurrentFloor.Changed += OnFloorChanged;
    void OnDisable() => CurrentFloor.Changed -= OnFloorChanged;

    void OnFloorChanged(FloorGrid grid)
    {
        if (grid == null) return;
        area = new Rect(-areaMargin, -areaMargin, grid.Width + areaMargin * 2f, grid.Height + areaMargin * 2f);
    }

    int[] head = Array.Empty<int>();
    int[] next = Array.Empty<int>();
    int[] cellOf = Array.Empty<int>();
    Vector2[] positions = Array.Empty<Vector2>();
    int columns, rows;

    void LateUpdate()
    {
        var zombies = Zombie.All;
        int n = zombies.Count;
        if (n < 2 || Time.timeScale <= 0f) return;

        float cellSize = minDistance;
        columns = Mathf.Max(1, Mathf.CeilToInt(area.width / cellSize));
        rows = Mathf.Max(1, Mathf.CeilToInt(area.height / cellSize));
        int cellCount = columns * rows;
        if (head.Length < cellCount) head = new int[cellCount];
        if (next.Length < n)
        {
            int size = Mathf.NextPowerOfTwo(n);
            next = new int[size];
            cellOf = new int[size];
            positions = new Vector2[size];
        }
        Array.Fill(head, -1, 0, cellCount);

        // Bucket zombies.
        for (int i = 0; i < n; i++)
        {
            Vector2 p = zombies[i].transform.position;
            positions[i] = p;
            if (zombies[i].Body.IsEntering)
            {
                cellOf[i] = -1; // a row still opening: its zombies overlap on purpose and follow a fixed path
                continue;
            }
            int cx = Mathf.FloorToInt((p.x - area.xMin) / cellSize);
            int cy = Mathf.FloorToInt((p.y - area.yMin) / cellSize);
            if (cx < 0 || cy < 0 || cx >= columns || cy >= rows)
            {
                cellOf[i] = -1;
                continue;
            }
            int c = cy * columns + cx;
            cellOf[i] = c;
            next[i] = head[c];
            head[c] = i;
        }

        // Push overlapping pairs apart (each pair once: j > i).
        float min2 = minDistance * minDistance;
        for (int i = 0; i < n; i++)
        {
            int c = cellOf[i];
            if (c < 0) continue;
            int cx = c % columns, cy = c / columns;
            for (int oy = -1; oy <= 1; oy++)
            {
                int y = cy + oy;
                if (y < 0 || y >= rows) continue;
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = cx + ox;
                    if (x < 0 || x >= columns) continue;
                    for (int j = head[y * columns + x]; j != -1; j = next[j])
                    {
                        if (j <= i) continue;
                        Vector2 d = positions[j] - positions[i];
                        float dist2 = d.sqrMagnitude;
                        if (dist2 >= min2) continue;

                        float dist = Mathf.Sqrt(dist2);
                        Vector2 dir = dist > 1e-5f ? d / dist : new Vector2(((i ^ j) & 1) == 0 ? 1f : -1f, 0.3f).normalized;
                        Vector2 push = dir * ((minDistance - dist) * 0.5f * stiffness);
                        positions[i] -= push;
                        positions[j] += push;
                    }
                }
            }
        }

        for (int i = 0; i < n; i++)
        {
            var t = zombies[i].transform;
            Vector3 old = t.position;
            if (old.x != positions[i].x || old.y != positions[i].y)
                t.position = new Vector3(positions[i].x, positions[i].y, old.z);
        }
    }
}

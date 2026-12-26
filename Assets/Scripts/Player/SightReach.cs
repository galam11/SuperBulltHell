using UnityEngine;

/// <summary>
/// How far the eye sees in every direction before a wall stops it. Glass and desks do not block sight.
/// Plain C#, shared by the game, its shader and the editor preview.
/// </summary>
public class SightReach
{
    /// <summary>Directions around the eye. VisionCone.shader has the same number.</summary>
    public const int Rays = 720;
    const float RaysPerRadian = Rays / (2f * Mathf.PI), Farthest = 100f, WallEdge = 0.1f;
    const int Samples = 5;

    readonly Vector2[] directions = new Vector2[Rays];
    /// <summary>1 / distance to the wall, four in a vector. Along a straight wall this blends exactly between two rays, a distance does not.</summary>
    readonly Vector4[] nearness = new Vector4[Rays / 4];
    FloorGrid tracedGrid;
    Vector2 tracedEye;

    /// <summary>For the shader.</summary>
    public Vector4[] Nearness => nearness;

    public SightReach()
    {
        for (int i = 0; i < Rays; i++) directions[i] = new Vector2(Mathf.Cos(i / RaysPerRadian), Mathf.Sin(i / RaysPerRadian));
    }

    /// <summary>Look around from <paramref name="eye"/>. Without a floor nothing blocks.</summary>
    public void Trace(FloorGrid grid, Vector2 eye)
    {
        if (grid == tracedGrid && eye == tracedEye) return;
        tracedGrid = grid;
        tracedEye = eye;
        for (int i = 0; i < Rays; i++)
            nearness[i >> 2][i & 3] = 1f / (grid != null ? DistanceToWall(grid, eye, directions[i]) : Farthest);
    }

    /// <summary>Walks from cell to cell along the ray until the first wall.</summary>
    static float DistanceToWall(FloorGrid grid, Vector2 eye, Vector2 direction)
    {
        var cell = FloorGrid.CellOf(eye);
        int stepX = direction.x > 0f ? 1 : -1, stepY = direction.y > 0f ? 1 : -1;
        float perCellX = Mathf.Abs(direction.x) > 1e-6f ? 1f / Mathf.Abs(direction.x) : float.MaxValue;
        float perCellY = Mathf.Abs(direction.y) > 1e-6f ? 1f / Mathf.Abs(direction.y) : float.MaxValue;
        float nextX = (stepX > 0 ? cell.x + 1 - eye.x : eye.x - cell.x) * perCellX;
        float nextY = (stepY > 0 ? cell.y + 1 - eye.y : eye.y - cell.y) * perCellY;
        while (true)
        {
            float distance = Mathf.Min(nextX, nextY);
            if (distance >= Farthest) return Farthest;
            if (nextX < nextY) { cell.x += stepX; nextX += perCellX; }
            else { cell.y += stepY; nextY += perCellY; }
            if (grid.Get(cell) == CellType.Wall) return Mathf.Max(distance, 0.01f); // outside the grid is wall too
        }
    }

    /// <summary>1 = nothing between the eye and the point, 0 = behind a wall. <paramref name="fade"/>: degrees over which a wall's shadow softens.</summary>
    public float Openness(Vector2 offset, float fade)
    {
        float distance = offset.magnitude, middle = Mathf.Atan2(offset.y, offset.x) * RaysPerRadian, width = fade * Mathf.Deg2Rad * RaysPerRadian;
        float open = 0f;
        for (int i = 0; i < Samples; i++)
        {
            float reach = 1f / NearnessAt(middle + width * ((float)i / (Samples - 1) - 0.5f));
            open += 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reach, reach + WallEdge, distance));
        }
        return open / Samples;
    }

    /// <summary>Distance to the wall in a direction.</summary>
    public float DistanceAt(Vector2 direction) => 1f / NearnessAt(Mathf.Atan2(direction.y, direction.x) * RaysPerRadian);

    float NearnessAt(float ray)
    {
        int first = Mathf.FloorToInt(ray);
        return Mathf.Lerp(Ray(first), Ray(first + 1), ray - first);
    }

    float Ray(int index)
    {
        index = (index % Rays + Rays) % Rays;
        return nearness[index >> 2][index & 3];
    }
}

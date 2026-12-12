using UnityEngine;

public enum CameraMode
{
    /// <summary>Whole floor on one screen, camera does not move.</summary>
    FixedFit,
    /// <summary>Camera follows the player, clamped to the floor. Use with wider floors.</summary>
    Follow,
}

/// <summary>
/// FixedFit: frames the whole floor (plus room for the HUD) and stays still.
/// Follow: follows the player at a fixed ortho size, clamped to the floor. Switch the mode in the Inspector.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    [SerializeField] CameraMode mode = CameraMode.FixedFit;
    [SerializeField, Min(2f)] float followSize = 6f;
    [Tooltip("World units kept free above the floor for the HUD (FixedFit).")]
    [SerializeField, Min(0f)] float hudMargin = 1.4f;
    [SerializeField, Min(0f)] float followSharpness = 8f;

    Camera cam;
    Rect bounds;
    Transform target;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    public void Frame(Rect floorBounds, Transform follow)
    {
        if (cam == null) Awake(); // may be called before our own Awake
        bounds = floorBounds;
        target = follow;
        if (mode == CameraMode.FixedFit)
        {
            float aspect = Mathf.Max(0.1f, cam.aspect);
            float byHeight = floorBounds.height * 0.5f + hudMargin;
            float byWidth = (floorBounds.width * 0.5f + 0.5f) / aspect;
            cam.orthographicSize = Mathf.Max(byHeight, byWidth);
            Vector2 c = floorBounds.center + new Vector2(0f, hudMargin * 0.5f);
            transform.position = new Vector3(c.x, c.y, -10f);
        }
        else
        {
            cam.orthographicSize = followSize;
            transform.position = Clamped(follow != null ? (Vector2)follow.position : floorBounds.center);
        }
    }

    void LateUpdate()
    {
        if (mode != CameraMode.Follow || target == null) return;
        Vector2 goal = Clamped(target.position);
        Vector2 now = transform.position;
        Vector2 next = Vector2.Lerp(now, goal, 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
        transform.position = new Vector3(next.x, next.y, -10f);
    }

    Vector3 Clamped(Vector2 p)
    {
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        float x = bounds.width <= halfW * 2f ? bounds.center.x : Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW);
        float y = bounds.height <= halfH * 2f ? bounds.center.y : Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH);
        return new Vector3(x, y, -10f);
    }
}

using UnityEngine;

/// <summary>An empty weapon the player threw away: flies, spins, stops at walls and fades. Only an effect, it hits nobody.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ThrownWeapon : MonoBehaviour
{
    [Tooltip("Start speed, cells per real second.")]
    [SerializeField, Min(0f)] float speed = 9f;
    [Tooltip("Degrees per real second at the start.")]
    [SerializeField] float spin = 900f;
    [Tooltip("Real seconds until it lies still.")]
    [SerializeField, Min(0.05f)] float flySeconds = 0.6f;
    [Tooltip("Real seconds it takes to fade out after that.")]
    [SerializeField, Min(0.05f)] float fadeSeconds = 0.5f;

    SpriteRenderer art;
    Vector2 direction;
    float age;

    public void Throw(WeaponDefinition weapon, Vector2 throwDirection)
    {
        art = GetComponent<SpriteRenderer>();
        WeaponView.Apply(art, weapon);
        direction = throwDirection;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    void Update()
    {
        if (Time.timeScale <= 0f || art == null) return;
        float dt = Time.unscaledDeltaTime;
        age += dt;
        float left = 1f - age / flySeconds;
        if (left > 0f)
        {
            Vector2 next = (Vector2)transform.position + direction * (speed * left * dt);
            var grid = CurrentFloor.Grid;
            if (grid == null || grid.Get(FloorGrid.CellOf(next)) == CellType.Floor) transform.position = next;
            transform.Rotate(0f, 0f, spin * left * dt);
            return;
        }
        var color = art.color;
        color.a = 1f - (age - flySeconds) / fadeSeconds;
        art.color = color;
        if (color.a <= 0f) Destroy(gameObject);
    }
}

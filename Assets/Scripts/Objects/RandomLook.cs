using UnityEngine;

/// <summary>Gives every copy of a prefab its own look: a random picture from a list, a random size and a random mirror.</summary>
public class RandomLook : MonoBehaviour
{
    [Tooltip("All of these show the same picked picture (for example a stain and its darker edge).")]
    [SerializeField] SpriteRenderer[] parts;
    [Tooltip("One is picked. Empty = keep the prefab's picture.")]
    [SerializeField] Sprite[] pictures;
    [Tooltip("Random size multiplier.")]
    [SerializeField] Vector2 scale = new(0.8f, 1.2f);
    [SerializeField] bool mirror = true;

    void Awake()
    {
        float size = Random.Range(scale.x, scale.y);
        float side = mirror && Random.value < 0.5f ? -1f : 1f;
        transform.localScale = Vector3.Scale(transform.localScale, new Vector3(size * side, size, 1f));
        if (pictures == null || pictures.Length == 0) return;
        var picture = pictures[Random.Range(0, pictures.Length)];
        foreach (var part in parts)
            if (part != null) part.sprite = picture;
    }
}

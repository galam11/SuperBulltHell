using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Creates any prefab at the player: particles, a sound, a thing of your own.</summary>
[Serializable]
public class CreateObjectEffect : ItemEffect
{
    public GameObject prefab;
    [Tooltip("Stays on the player instead of on the floor.")]
    public bool followPlayer;
    [Tooltip("Seconds of game time until it is removed. 0 = it takes care of itself.")]
    [Min(0f)] public float removeAfter = 2f;

    public override bool Lasts => false;
    public override string Describe() => $"Creates {(prefab != null ? prefab.name : "(no prefab)")}";
    public override bool IsUseful(PlayerItems player) => prefab != null;

    public override void Apply(PlayerItems player)
    {
        var created = Object.Instantiate(prefab, player.transform.position, Quaternion.identity, followPlayer ? player.transform : null);
        if (removeAfter > 0f) Object.Destroy(created, removeAfter);
    }
}

using UnityEngine;

/// <summary>Puts weapon pickups on every new floor, chosen by <see cref="WeaponPlacer"/>, and clears the old floor's.</summary>
public class WeaponSpawner : MonoBehaviour
{
    [Tooltip("Weapons are placed after the floor starts, once its desks exist.")]
    [SerializeField] RunManager run;
    [SerializeField] WeaponPickup pickupPrefab;
    [Tooltip("Used by floors whose template has no table of its own.")]
    [SerializeField] WeaponSpawnTable defaultTable;

    Transform root;

    void OnEnable()
    {
        if (run != null) run.FloorStarted += OnFloorStarted;
    }

    void OnDisable()
    {
        if (run != null) run.FloorStarted -= OnFloorStarted;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason _)
    {
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Weapons").transform;
        root.SetParent(transform, false);

        var table = floor.Template != null && floor.Template.weaponSpawns != null ? floor.Template.weaponSpawns : defaultTable;
        // A locked floor has a fixed layout, but its weapons still change from run to run.
        int seed = floor.IsLocked ? Random.Range(0, int.MaxValue) : floor.Seed;
        foreach (var placement in WeaponPlacer.Choose(floor.Grid, table, new System.Random(seed)))
        {
            Vector2 position = FloorGrid.Center(placement.Cell);
            var pickup = Instantiate(pickupPrefab, position, Quaternion.identity, root);
            pickup.Set(placement.Weapon, placement.Weapon.ammo);
            if (placement.Surface == WeaponSurface.Desk) pickup.PlaceOn(Desk.FindOverlap(position, 0.1f));
        }
    }
}

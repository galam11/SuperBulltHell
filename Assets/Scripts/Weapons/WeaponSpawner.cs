using UnityEngine;

/// <summary>
/// Puts weapon pickups on every new floor, chosen by <see cref="WeaponPlacer"/> from the <see cref="WeaponSpawn"/>s on the
/// floor's objects, and clears the old floor's.
/// </summary>
public class WeaponSpawner : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] WeaponPickup pickupPrefab;

    Transform root;
    GeneratedFloor pending;
    int startedFrame;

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
        // One frame later every object of the new floor exists and the old floor's are gone.
        pending = floor;
        startedFrame = Time.frameCount;
    }

    void LateUpdate()
    {
        if (pending == null || Time.frameCount == startedFrame) return;
        Place(pending);
        pending = null;
    }

    void Place(GeneratedFloor floor)
    {
        // A locked floor has a fixed layout, but its weapons still change from run to run.
        int seed = floor.IsLocked ? Random.Range(0, int.MaxValue) : floor.Seed;
        foreach (var placement in WeaponPlacer.Choose(floor.Grid, WeaponSpawn.All, new System.Random(seed)))
        {
            var pickup = Instantiate(pickupPrefab, placement.On.transform.position, Quaternion.identity, root);
            pickup.Set(placement.Weapon, placement.Weapon.ammo);
            pickup.PlaceOn(placement.On.transform);
        }
    }
}

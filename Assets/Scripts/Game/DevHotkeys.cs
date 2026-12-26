using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Developer / presentation keys, kept apart from gameplay input:
/// R regenerates the floor, Tab toggles the debug view, P toggles the autopilot,
/// V shows or hides the zombies outside the vision cone (dimly),
/// G puts the next weapon of the project in the player's hand (Editor only).
/// Disable this component in a release build.
/// </summary>
public class DevHotkeys : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] PathAutopilot autopilot;

    [SerializeField] Key regenerateKey = Key.R;
    [SerializeField] Key debugKey = Key.Tab;
    [SerializeField] Key autopilotKey = Key.P;
    [SerializeField] Key nextWeaponKey = Key.G;
    [SerializeField] Key dimZombiesKey = Key.V;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[debugKey].wasPressedThisFrame) DebugView.Toggle();
        if (keyboard[autopilotKey].wasPressedThisFrame && autopilot != null) autopilot.Toggle();
        if (keyboard[regenerateKey].wasPressedThisFrame && run != null) run.Regenerate();
        if (keyboard[dimZombiesKey].wasPressedThisFrame && run != null && run.Shooter.TryGetComponent<VisionCone>(out var vision))
            vision.DimZombiesOutside = !vision.DimZombiesOutside;
#if UNITY_EDITOR
        if (keyboard[nextWeaponKey].wasPressedThisFrame && run != null) NextWeapon(run.Shooter);
#endif
    }

#if UNITY_EDITOR
    /// <summary>Goes through every weapon asset, so a new weapon can be tried without adding it anywhere.</summary>
    static void NextWeapon(PlayerShooter shooter)
    {
        var guids = UnityEditor.AssetDatabase.FindAssets("t:WeaponDefinition");
        if (shooter == null || guids.Length == 0) return;
        string current = shooter.Weapon != null
            ? UnityEditor.AssetDatabase.AssetPathToGUID(UnityEditor.AssetDatabase.GetAssetPath(shooter.Weapon)) : "";
        int next = (System.Array.IndexOf(guids, current) + 1) % guids.Length;
        var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[next]));
        shooter.Equip(weapon, weapon.ammo);
    }
#endif
}

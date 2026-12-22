using UnityEngine;

/// <summary>Shows "E: Shotgun (4)" above the weapon the player can pick up.</summary>
public class WeaponPromptView : MonoBehaviour
{
    [SerializeField] WeaponPicker picker;
    [Tooltip("Cells above the weapon.")]
    [SerializeField] float height = 0.7f;

    void OnGUI()
    {
        var cam = Camera.main;
        if (picker == null || picker.Nearest == null || cam == null) return;
        float width = GuiStyles.Begin();
        var pickup = picker.Nearest;
        Vector3 view = cam.WorldToViewportPoint(pickup.transform.position + Vector3.up * height);
        var area = new Rect(view.x * width - 200f, (1f - view.y) * GuiStyles.ReferenceHeight - 20f, 400f, 40f);
        GUI.Label(area, $"{picker.PickUpKey}: {pickup.Weapon.name} ({pickup.Ammo})", GuiStyles.LabelCenter);
    }
}

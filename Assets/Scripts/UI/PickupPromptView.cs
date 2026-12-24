using UnityEngine;

/// <summary>Shows "E: Shotgun (4)" above the thing the player can pick up, and what an item does.</summary>
public class PickupPromptView : MonoBehaviour
{
    const float Width = 760f, TitleHeight = 40f, BottomSpace = 8f;

    [SerializeField] PickupCollector picker;
    [Tooltip("Cells above the thing.")]
    [SerializeField] float height = 0.7f;

    void OnGUI()
    {
        var cam = Camera.main;
        if (picker == null || picker.Nearest == null || cam == null) return;
        float screenWidth = GuiStyles.Begin();
        var pickup = picker.Nearest;
        string details = pickup.Details;
        Vector3 view = cam.WorldToViewportPoint(pickup.transform.position + Vector3.up * height);
        float x = Mathf.Clamp(view.x * screenWidth - Width * 0.5f, 0f, Mathf.Max(0f, screenWidth - Width));
        float y = (1f - view.y) * GuiStyles.ReferenceHeight - TitleHeight * 0.5f;
        if (details != "")
        {
            float detailsHeight = GuiStyles.SmallCenter.CalcHeight(new GUIContent(details), Width) + BottomSpace;
            y = Mathf.Max(0f, y - detailsHeight);
            GUI.Box(new Rect(x, y, Width, TitleHeight + detailsHeight), GUIContent.none, GuiStyles.Panel);
            GUI.Label(new Rect(x, y + TitleHeight, Width, detailsHeight), details, GuiStyles.SmallCenter);
        }
        string title = picker.CanTakeNearest ? $"{picker.PickUpKey}: {pickup.Title}" : $"{pickup.Title} (no use now)";
        GUI.Label(new Rect(x, y, Width, TitleHeight), title, GuiStyles.LabelCenter);
    }
}

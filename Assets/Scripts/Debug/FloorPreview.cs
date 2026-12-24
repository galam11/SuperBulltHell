using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Edit-mode floor preview in the Scene view (no Play needed): runs the same PCG pipeline as the game
/// and draws it as Gizmos. Use the component menu to step through seeds and floors.
/// The preview floor uses that floor's section template, or its special floor.
/// </summary>
public class FloorPreview : MonoBehaviour
{
    [Tooltip("Tower to preview. Empty = the tower of the LevelGenerator above this object.")]
    [SerializeField] TowerAsset tower;
    [FormerlySerializedAs("floorSettings")]
    [SerializeField] FloorSettings fallbackFloorSettings;
    [SerializeField] RunSettings runSettings;

    [SerializeField] bool showPreview = true;
    [SerializeField, Min(1)] int previewFloor = 3;
    [SerializeField] int previewSeed = 12345;

    [ContextMenu("Preview: next seed")]
    void NextSeed() => previewSeed++;

    [ContextMenu("Preview: previous seed")]
    void PreviousSeed() => previewSeed--;

    [ContextMenu("Preview: next floor")]
    void NextFloor() => previewFloor++;

    [ContextMenu("Preview: previous floor")]
    void PreviousFloor() => previewFloor = Mathf.Max(1, previewFloor - 1);

    void OnDrawGizmos()
    {
        if (Application.isPlaying || !showPreview) return;
        var shown = tower;
        if (shown == null)
        {
            var level = GetComponentInParent<LevelGenerator>();
            if (level != null) shown = level.Tower;
        }
        if (shown == null || fallbackFloorSettings == null || runSettings == null) return;
        // Regenerated on every repaint (cheap), so edits to the settings assets show up immediately.
        var preview = TowerPipeline.Generate(shown, previewFloor, previewSeed, fallbackFloorSettings, runSettings);
        FloorDebugGizmos.Draw(preview.Grid, preview.DangerCells, preview.SafePath, preview.Director);
    }
}

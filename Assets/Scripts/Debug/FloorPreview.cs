using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Edit-mode floor preview in the Scene view (no Play needed): runs the same PCG pipeline as the game
/// and draws it as Gizmos. Use the component menu to step through seeds and floors.
/// With a tower, the preview floor uses that floor's section template or locked layout.
/// </summary>
public class FloorPreview : MonoBehaviour
{
    [Tooltip("Optional: preview the tower's floors (templates and locked layouts). Empty = Floor Settings only.")]
    [SerializeField] TowerAsset tower;
    [FormerlySerializedAs("floorSettings")]
    [SerializeField] FloorSettings fallbackFloorSettings;
    [SerializeField] RunSettings runSettings;
    [SerializeField] DirectorSettings directorSettings;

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
        if (fallbackFloorSettings == null || runSettings == null || directorSettings == null) return;
        // Regenerated on every repaint (cheap), so edits to the settings assets show up immediately.
        var preview = TowerPipeline.Generate(tower, previewFloor, previewSeed, fallbackFloorSettings, runSettings, directorSettings);
        FloorDebugGizmos.Draw(preview.Grid, preview.DangerCells, preview.SafePath, preview.Director);
    }
}

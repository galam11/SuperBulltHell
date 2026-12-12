using UnityEngine;

/// <summary>
/// Edit-mode floor preview in the Scene view (no Play needed): runs the same PCG pipeline as the game
/// and draws it as Gizmos. Use the component menu to step through seeds and floors.
/// </summary>
public class FloorPreview : MonoBehaviour
{
    [SerializeField] FloorSettings floorSettings;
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
        if (floorSettings == null || runSettings == null || directorSettings == null) return;
        // Regenerated on every repaint (cheap), so edits to the settings assets show up immediately.
        var preview = FloorPipeline.Generate(previewFloor, previewSeed, floorSettings, runSettings, directorSettings);
        FloorDebugGizmos.Draw(preview.Grid, preview.Danger, preview.Path, preview.Director);
    }
}

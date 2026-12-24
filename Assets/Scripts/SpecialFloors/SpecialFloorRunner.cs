using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the parts of a <see cref="SpecialFloor"/> while the player is on it, and keeps the stairwell closed until the parts that hold it
/// are done. Gives the parts what they need from the scene. Does nothing on normal floors.
/// </summary>
public class SpecialFloorRunner : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] PlayerItems items;
    [SerializeField] HordeManager horde;
    [SerializeField] UpgradeOffer upgrades;
    [Tooltip("Shown on the stairwell while it is closed.")]
    [SerializeField] GameObject closedExitPrefab;

    readonly List<(FloorPart part, FloorPartRun run)> parts = new();
    Transform root;
    GameObject closedExit;
    string message = "";
    float messageLeft;

    public GeneratedFloor Floor { get; private set; }
    public PlayerItems Player => items;
    public HordeManager Horde => horde;
    public UpgradeOffer Upgrades => upgrades;
    /// <summary>Everything a part creates goes under here and is removed with the floor.</summary>
    public Transform Root => root;
    /// <summary>Runs started since the game was opened, 1 = the first.</summary>
    public int RunNumber { get; private set; }
    public bool ExitIsOpen { get; private set; } = true;
    /// <summary>The line a part says now, or empty.</summary>
    public string Message => messageLeft > 0f ? message : "";
    /// <summary>The boss being fought, or null.</summary>
    public Boss Boss { get; set; }

    void OnEnable()
    {
        run.FloorStarted += OnFloorStarted;
        run.Descending += OnFloorLeft;
        run.Downed += OnFloorLeft;
        run.Won += OnFloorLeft;
        items.GetComponent<PlayerMonitor>().Happened += OnHappened;
    }

    void OnDisable()
    {
        run.FloorStarted -= OnFloorStarted;
        run.Descending -= OnFloorLeft;
        run.Downed -= OnFloorLeft;
        run.Won -= OnFloorLeft;
        if (items != null) items.GetComponent<PlayerMonitor>().Happened -= OnHappened;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason reason)
    {
        Stop();
        if (reason == FloorStartReason.RunStart) RunNumber++;
        Floor = floor;
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Special Floor Objects").transform;
        root.SetParent(transform, false);
        if (floor.Special == null) return;
        // Before the parts, so they keep away from what stands there.
        if (floor.Special.HasLayout && floor.Special.objects != null)
            Instantiate(floor.Special.objects, Vector3.zero, Quaternion.identity, root).Begin(this);
        foreach (var part in floor.Special.parts)
        {
            var started = part?.Play(this);
            if (started != null) parts.Add((part, started));
        }
        UpdateExit();
    }

    void OnFloorLeft(int _) => Stop();

    void OnHappened(PlayerEvent happened)
    {
        foreach (var (_, part) in parts) part.On(happened);
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        messageLeft -= Time.unscaledDeltaTime;
        foreach (var (_, part) in parts) part.Tick(Time.deltaTime, Time.unscaledDeltaTime);
        if (parts.Count > 0) UpdateExit();
    }

    /// <summary>Show a line on screen for some real seconds.</summary>
    public void Say(string text, float seconds)
    {
        message = text;
        messageLeft = seconds;
    }

    /// <summary>What the player has to do before the stairwell opens, one line for each part.</summary>
    public string Goals()
    {
        string goals = "";
        foreach (var (_, part) in parts)
            if (!part.IsDone && part.Goal != "") goals += (goals == "" ? "" : "\n") + part.Goal;
        return goals;
    }

    void UpdateExit()
    {
        ExitIsOpen = !parts.Exists(p => p.part.HoldsExit && !p.run.IsDone);
        if (!ExitIsOpen && closedExit == null && closedExitPrefab != null)
            closedExit = Instantiate(closedExitPrefab, FloorGrid.Center(Floor.Grid.Exit), Quaternion.identity, root);
        else if (ExitIsOpen && closedExit != null) Destroy(closedExit);
    }

    void Stop()
    {
        foreach (var (_, part) in parts) part.End();
        parts.Clear();
        ExitIsOpen = true;
        messageLeft = 0f;
        Boss = null;
    }
}

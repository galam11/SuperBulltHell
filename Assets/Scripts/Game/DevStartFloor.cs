/// <summary>
/// One-shot "start the run on floor N" request from the Tower Builder's Play-from-here button.
/// Stored in the Editor's SessionState so it survives the domain reload when entering Play mode.
/// Always 0 (no request) in builds.
/// </summary>
public static class DevStartFloor
{
    const string Key = "SuperBulltHell.DevStartFloor";

    /// <summary>The requested floor (0 = none), cleared after reading.</summary>
    public static int Consume()
    {
#if UNITY_EDITOR
        int floor = UnityEditor.SessionState.GetInt(Key, 0);
        UnityEditor.SessionState.EraseInt(Key);
        return floor;
#else
        return 0;
#endif
    }

#if UNITY_EDITOR
    public static void Request(int floor) => UnityEditor.SessionState.SetInt(Key, floor);
#endif
}

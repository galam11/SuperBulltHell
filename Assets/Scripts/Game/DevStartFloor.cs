/// <summary>
/// One-shot requests from the editor windows: "start the run on floor N" (Play from here) and "play only this special floor".
/// Stored in the Editor's SessionState so it survives the domain reload when entering Play mode.
/// Always 0 (no request) in builds.
/// </summary>
public static class DevStartFloor
{
    const string Key = "SuperBulltHell.DevStartFloor";
    const string SpecialKey = "SuperBulltHell.DevSpecialFloor";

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

    /// <summary>The special floor to play alone (null = none), cleared after reading.</summary>
    public static SpecialFloor ConsumeSpecial()
    {
#if UNITY_EDITOR
        string path = UnityEditor.SessionState.GetString(SpecialKey, "");
        UnityEditor.SessionState.EraseString(SpecialKey);
        return path == "" ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<SpecialFloor>(path);
#else
        return null;
#endif
    }

#if UNITY_EDITOR
    public static void Request(int floor) => UnityEditor.SessionState.SetInt(Key, floor);
    public static void Request(SpecialFloor floor) => UnityEditor.SessionState.SetString(SpecialKey, UnityEditor.AssetDatabase.GetAssetPath(floor));
#endif
}

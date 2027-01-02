using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the sound assets from the recordings in Assets/Audio (music tracks, <see cref="SoundSettings"/>, the Sound prefab), only if missing,
/// gives floors without music their track, and puts the prefab in the open scene.
/// </summary>
public static class SoundSetup
{
    const string MusicDir = "Assets/Audio/Music", EffectsDir = "Assets/Audio/Effects";
    const string TrackDir = "Assets/Settings/Music", SettingsPath = "Assets/Settings/Game/SoundSettings.asset";
    const string PrefabDir = "Assets/Prefabs/Audio", PrefabPath = PrefabDir + "/Sound.prefab";
    const string TemplateDir = "Assets/Settings/Game/", SpecialDir = "Assets/Settings/Special Floors/";
    const int VoiceCount = 16;

    static readonly (string track, string[] floors)[] FloorMusic =
    {
        ("01 Rooftop", new[] { SpecialDir + "Roof" }),
        ("03 Empty Offices", new[] { TemplateDir + "FloorSettings", TemplateDir + "OfficeFloorSettings" }),
        ("05 Barricades", new[] { TemplateDir + "CafeteriaFloorSettings" }),
        ("06 The Vents", new[] { TemplateDir + "GymFloorSettings" }),
        ("07 The Locked Floor", new[] { TemplateDir + "ServerRoomFloorSettings" }),
        ("09 The Lost Lobby", new[] { TemplateDir + "ParkingGarageFloorSettings" }),
        ("10 Subject Zero", new[] { SpecialDir + "Subject Zero" }),
        ("Safe Room", new[] { SpecialDir + "Safe Zone" }),
    };

    [MenuItem("SuperBulltHell/Set Up Sound")]
    static void SetUp()
    {
        var run = Object.FindAnyObjectByType<RunManager>();
        if (run == null)
        {
            Debug.LogWarning("Open the Game scene first.");
            return;
        }
        CreateAssets();
        ConnectScene();
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Sound is set up. Save the scene to keep it.");
    }

    /// <summary>Adds the Sound prefab, if the scene has none, and connects it to the run and the player.</summary>
    public static void ConnectScene()
    {
        var sounds = Object.FindAnyObjectByType<GameSounds>();
        if (sounds == null) sounds = ((GameObject)PrefabUtility.InstantiatePrefab(LoadOrCreatePrefab())).GetComponent<GameSounds>();
        var run = Object.FindAnyObjectByType<RunManager>();
        Fill(sounds, ("run", run), ("specialFloors", Object.FindAnyObjectByType<SpecialFloorRunner>()),
            ("player", Object.FindAnyObjectByType<PlayerMonitor>()));
        Fill(sounds.GetComponent<MusicPlayer>(), ("run", run));
    }

    public static void CreateAssets()
    {
        ImportClips();
        Directory.CreateDirectory(TrackDir);
        foreach (var (name, floors) in FloorMusic)
        {
            var track = LoadOrCreate<MusicTrack>($"{TrackDir}/{name}.asset", t =>
            {
                t.loop = Music(name);
                t.frozenLoop = AssetDatabase.FindAssets("t:AudioClip", new[] { MusicDir }).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileNameWithoutExtension(p) == name + " (frozen)")
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault();
            });
            foreach (var floor in floors) GiveMusic($"{floor}.asset", track);
        }
        LoadOrCreate<SoundSettings>(SettingsPath, FillSettings);
        LoadOrCreatePrefab();
        AssetDatabase.SaveAssets();
    }

    static void GiveMusic(string floorPath, MusicTrack track)
    {
        var floor = AssetDatabase.LoadAssetAtPath<ScriptableObject>(floorPath);
        if (floor == null) return;
        var so = new SerializedObject(floor);
        var music = so.FindProperty("music");
        if (music.objectReferenceValue != null) return;
        music.objectReferenceValue = track;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void FillSettings(SoundSettings s)
    {
        s.runStartMusic = Music("Game Start (helicopter)");
        s.stairsMusic = Music("Stairs Down");
        s.deathMusic = Music("Fallen (helicopter rescue)");
        s.winMusic = Music("Ending");

        s.shot = Cue("Player/pistol_shot_", 0.7f, 0.05f, 0.04f);
        s.weaponRanOut = Cue("Player/pistol_empty", 0.8f);
        s.pickUp = Cue("Player/ammo_pickup", 0.8f);
        s.heal = Cue("Player/heal", 0.7f);
        s.hurt = Cue("Player/hurt_", 0.9f, 0.05f);
        s.playerDeath = Cue("Player/death", 1f);
        s.footstep = Cue("Player/footstep_", 0.35f, 0.08f);
        s.heartbeatLoop = Effect("Player/low_health_heartbeat_loop");

        s.frozenAirLoop = Effect("Time/frozen_air_loop");

        s.zombieHitsPlayer = Cue("Zombies/attack_", 0.8f, 0.05f);
        s.zombieDeath = Cue("Zombies/death_", 0.8f, 0.08f);
        s.groan = Cue("Zombies/groan_", 0.7f, 0.08f, 0.5f);
        s.hordeLoop = Effect("Zombies/horde_loop");

        s.doorOpens = Cue("World/door_breach", 0.8f, 0.05f, 0.25f);
        s.elevatorOpens = Cue("World/elevator_ding", 0.7f, 0f, 0.25f);
        s.windowBreaks = Cue("World/window_smash", 0.8f, 0.05f, 0.25f);
        s.ventBursts = Cue("World/vent_burst", 0.8f, 0.05f, 0.25f);
        s.stairwellDoor = Cue("World/stairwell_door", 0.8f);
        s.textLine = Cue("UI/text_blip_", 0.6f);

        s.bossAppears = Cue("Subject Zero/roar", 1f);
        s.bossHit = Cue("Subject Zero/hit_", 0.8f, 0.05f);
        s.bossDeath = Cue("Subject Zero/death", 1f);
    }

    static GameObject LoadOrCreatePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing;

        var settings = AssetDatabase.LoadAssetAtPath<SoundSettings>(SettingsPath);
        // Every sound is 2D (SoundPlayer works out side and distance), so it does not matter where the listener is.
        var go = new GameObject("Sound", typeof(AudioListener));
        var voices = new GameObject("Voices");
        voices.transform.SetParent(go.transform, false);
        var player = go.AddComponent<SoundPlayer>();
        Fill(player, ("settings", settings));
        var so = new SerializedObject(player);
        var list = so.FindProperty("voices");
        list.arraySize = VoiceCount;
        for (int i = 0; i < VoiceCount; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = Source(voices, false);
        so.ApplyModifiedPropertiesWithoutUndo();

        Fill(go.AddComponent<GameSounds>(), ("settings", settings), ("heartbeat", Loop(go, "Heartbeat Loop")),
            ("frozenAir", Loop(go, "Frozen Air Loop")), ("horde", Loop(go, "Horde Loop")));

        var music = new GameObject("Music");
        music.transform.SetParent(go.transform, false);
        var musicPlayer = go.AddComponent<MusicPlayer>();
        Fill(musicPlayer, ("settings", settings), ("shortPieces", Source(music, false)));
        so = new SerializedObject(musicPlayer);
        var decks = so.FindProperty("decks");
        decks.arraySize = 2;
        for (int i = 0; i < decks.arraySize; i++)
        {
            decks.GetArrayElementAtIndex(i).FindPropertyRelative("loop").objectReferenceValue = Source(music, true);
            decks.GetArrayElementAtIndex(i).FindPropertyRelative("frozenLoop").objectReferenceValue = Source(music, true);
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(PrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SoundLoop Loop(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Source(go, true);
        return go.AddComponent<SoundLoop>();
    }

    static AudioSource Source(GameObject go, bool loop)
    {
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    /// <summary>Music stays compressed in memory (long, few at once); effects are unpacked so they start at once.</summary>
    static void ImportClips()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicDir, EffectsDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var wanted = path.StartsWith(MusicDir) ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            var sample = importer.defaultSampleSettings;
            if (sample.loadType == wanted && sample.preloadAudioData) continue;
            sample.loadType = wanted;
            sample.preloadAudioData = true; // the loop and its frozen twin must be ready to start together
            sample.compressionFormat = AudioCompressionFormat.Vorbis;
            sample.quality = 0.7f;
            importer.defaultSampleSettings = sample;
            importer.SaveAndReimport();
        }
    }

    static AudioClip Music(string name) => Clips(MusicDir + "/" + name).FirstOrDefault();
    static AudioClip Effect(string name) => Clips(EffectsDir + "/" + name).FirstOrDefault();

    /// <summary>Every recording whose path starts with this, whatever its file type.</summary>
    static AudioClip[] Clips(string pathStart)
    {
        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Path.GetDirectoryName(pathStart).Replace('\\', '/') })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith(pathStart)).OrderBy(p => p.Length).ThenBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        if (clips.Length == 0) Debug.LogWarning($"No recording at {pathStart}.");
        return clips;
    }

    static SoundCue Cue(string name, float volume, float pitchChange = 0f, float minSecondsBetween = 0.05f) => new()
    {
        clips = Clips(EffectsDir + "/" + name),
        volume = volume,
        pitch = new Vector2(1f - pitchChange, 1f + pitchChange),
        minSecondsBetween = minSecondsBetween,
    };

    static T LoadOrCreate<T>(string path, System.Action<T> fill) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<T>();
        fill(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void Fill(Object target, params (string property, Object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (property, value) in values) so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="WeaponDefinition"/> (also shown inside the Weapon Builder): a shooting range, the picture
/// with draggable hand and muzzle points, the numbers in groups, and where the weapon can be found.
/// </summary>
[CustomEditor(typeof(WeaponDefinition))]
public class WeaponDefinitionEditor : Editor
{
    const float RangeHeight = 230f, PictureHeight = 130f, MaxFrameSeconds = 0.1f;

    readonly List<WeaponSpawnTable> tables = new();
    PlayerSettings playerSettings;
    WeaponPreview preview;
    GameObject model;
    bool flipX, flipY;
    double lastTime;

    WeaponDefinition Weapon => (WeaponDefinition)target;

    void OnEnable()
    {
        preview = new WeaponPreview(Weapon);
        foreach (var guid in AssetDatabase.FindAssets("t:WeaponSpawnTable"))
            tables.Add(AssetDatabase.LoadAssetAtPath<WeaponSpawnTable>(AssetDatabase.GUIDToAssetPath(guid)));
        playerSettings = AssetDatabase.LoadAssetAtPath<PlayerSettings>("Assets/Settings/Game/PlayerSettings.asset");
        lastTime = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
    }

    void OnDisable() => EditorApplication.update -= Tick;

    void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Min((float)(now - lastTime), MaxFrameSeconds);
        if (dt < 1f / 60f) return;
        lastTime = now;
        preview.Advance(dt);
        Repaint();
    }

    public override void OnInspectorGUI()
    {
        DrawRange();
        serializedObject.Update();

        Title("Picture");
        DrawPicture();
        Title("Trigger");
        Fields("ammo", "fireMode", "cooldown", "shotsPerTrigger");
        if (Weapon.shotsPerTrigger > 1) Fields("burstInterval");
        Fields("bulletsPerShot");
        if (Weapon.bulletsPerShot > 1) Fields("spreadAngle");
        Fields("randomAngle");
        Title("Bullet");
        Fields("bulletPierce", "bulletRange", "bulletSpeed", "bulletDeskDamage", "bulletColor", "bulletScale");
        Title("Time");
        Fields("timePush", "timePushSeconds");
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox($"Standing still, one trigger pull moves the world {preview.WorldSecondsPerTrigger():0.00} extra seconds.", MessageType.None);

        Title("Where it is found");
        DrawFound();
    }

    static void Title(string text)
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    void Fields(params string[] names)
    {
        foreach (string field in names) EditorGUILayout.PropertyField(serializedObject.FindProperty(field));
    }

    void DrawRange()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Fire", GUILayout.Width(60))) preview.Fire();
            if (GUILayout.Button("Restart", GUILayout.Width(60))) preview.Restart();
            var shooter = Application.isPlaying ? FindAnyObjectByType<PlayerShooter>() : null;
            using (new EditorGUI.DisabledScope(shooter == null))
                if (GUILayout.Button(new GUIContent("Give to player", "While the game is playing."), GUILayout.Width(100)))
                    shooter.Equip(Weapon, Weapon.ammo);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"ammo {preview.Ammo}/{Weapon.ammo}   kills {preview.Kills}   time x{preview.TimeScale:0.00}", EditorStyles.miniLabel);
        }
        preview.OnGUI(GUILayoutUtility.GetRect(10f, RangeHeight, GUILayout.ExpandWidth(true)));
        EditorGUILayout.LabelField("Aim with the mouse, click (or hold) to shoot. Orange bar = how fast the world runs.", EditorStyles.centeredGreyMiniLabel);
    }

    void DrawPicture()
    {
        Fields("picture");
        if (Weapon.picture != null)
        {
            if (WeaponPictureGUI.EditPoints(GUILayoutUtility.GetRect(10f, PictureHeight, GUILayout.ExpandWidth(true)), Weapon))
                serializedObject.Update();
            EditorGUILayout.LabelField("Drag the blue point to the hand and the orange one to the end of the barrel.", EditorStyles.centeredGreyMiniLabel);
        }
        Fields("length", "pictureTint");
        using (new EditorGUILayout.HorizontalScope())
        {
            model = (GameObject)EditorGUILayout.ObjectField(new GUIContent("From a 3D model",
                "Drop a model and press Make: draws its side view as a sprite in Assets/Art/Weapons. Flip it if the barrel points left or it is upside down."),
                model, typeof(GameObject), false);
            flipX = GUILayout.Toggle(flipX, "Flip X", EditorStyles.miniButton, GUILayout.Width(48));
            flipY = GUILayout.Toggle(flipY, "Flip Y", EditorStyles.miniButton, GUILayout.Width(48));
            using (new EditorGUI.DisabledScope(model == null))
                if (GUILayout.Button("Make", EditorStyles.miniButton, GUILayout.Width(48)))
                {
                    var sprite = ModelPictureMaker.Make(model, flipX, flipY);
                    if (sprite != null) serializedObject.FindProperty("picture").objectReferenceValue = sprite;
                }
        }
    }

    /// <summary>The run's first weapon, and this weapon's weight on every surface of every spawn table (0 = never).</summary>
    void DrawFound()
    {
        if (playerSettings != null)
        {
            bool starts = playerSettings.startingWeapon == Weapon;
            bool now = EditorGUILayout.Toggle(new GUIContent("Starting weapon", "In hand at the start of every run."), starts);
            if (now != starts)
            {
                Undo.RecordObject(playerSettings, "Change starting weapon");
                playerSettings.startingWeapon = now ? Weapon : null;
                EditorUtility.SetDirty(playerSettings);
            }
        }
        foreach (var table in tables)
        {
            if (table == null) continue;
            foreach (var surface in table.surfaces)
            {
                var choice = surface.weapons.Find(w => w.weapon == Weapon);
                float weight = choice?.weight ?? 0f;
                float changed = EditorGUILayout.Slider(new GUIContent($"{surface.surface} ({table.name})",
                    "How often this surface picks this weapon, relative to its other weapons. 0 = never."), weight, 0f, 10f);
                if (Mathf.Approximately(changed, weight)) continue;
                Undo.RecordObject(table, "Change weapon weight");
                if (changed <= 0f) surface.weapons.Remove(choice);
                else if (choice != null) choice.weight = changed;
                else surface.weapons.Add(new WeightedWeapon { weapon = Weapon, weight = changed });
                EditorUtility.SetDirty(table);
            }
        }
    }
}

using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="ItemDefinition"/> (also shown inside the Item Builder): picture, story, how it is used, its effects and its
/// rules (when, if, do). Effects and conditions are added from a menu of every such class (<see cref="PartListGUI"/>). Says in words what the item will do. Where an item
/// appears is set on the objects of the floor (<see cref="ObjectSpawn"/>), not here.
/// </summary>
[CustomEditor(typeof(ItemDefinition))]
public class ItemDefinitionEditor : Editor
{
    const float PictureHeight = 90f;

    GameObject pickup;

    ItemDefinition Item => (ItemDefinition)target;

    void OnEnable() => pickup = ItemPickupPrefabs.Find(Item);

    public override void OnInspectorGUI()
    {
        DrawSummary();
        serializedObject.Update();
        Title("Picture");
        DrawPicture(GUILayoutUtility.GetRect(10f, PictureHeight, GUILayout.ExpandWidth(true)), Item);
        Fields("picture", "pictureTint", "size");
        Title("Story");
        Fields("story");
        Title("At once");
        PartListGUI.Draw(serializedObject.FindProperty("effects"), typeof(ItemEffect), "Effect", "Add effect");
        Title("Rules: when something happens");
        DrawRules();
        Title("Use");
        Fields("use");
        if (Item.KeepsWorking)
        {
            DrawDuration(serializedObject.FindProperty("lasts"), "Works for");
            Fields("maxCopies");
        }
        serializedObject.ApplyModifiedProperties();
        DrawPickup();
    }

    /// <summary>Draw an item's picture as big as fits, in its own proportions.</summary>
    public static void DrawPicture(Rect area, ItemDefinition item)
    {
        var sprite = item.picture;
        if (sprite == null) return;
        var old = GUI.color;
        GUI.color = item.pictureTint;
        var texture = sprite.texture;
        var part = sprite.rect;
        float scale = Mathf.Min(area.width / part.width, area.height / part.height);
        var size = part.size * scale;
        GUI.DrawTextureWithTexCoords(new Rect(area.center - size * 0.5f, size), texture,
            new Rect(part.x / texture.width, part.y / texture.height, part.width / texture.width, part.height / texture.height));
        GUI.color = old;
    }

    void DrawSummary()
    {
        string summary = Item.Summary();
        if (summary == "") EditorGUILayout.HelpBox("This item does nothing yet. Add an effect.", MessageType.Warning);
        else EditorGUILayout.HelpBox((Item.use == ItemUse.WithKey ? "Pocket item, used with a key:\n" : "When picked up:\n") + summary, MessageType.Info);
        var player = Application.isPlaying ? FindAnyObjectByType<PlayerItems>() : null;
        using (new EditorGUI.DisabledScope(player == null || !player.CanTake(Item)))
            if (GUILayout.Button(new GUIContent("Give to player", "While the game is playing."), GUILayout.Width(110))) player.Take(Item);
    }

    void DrawRules()
    {
        var rules = serializedObject.FindProperty("rules");
        int remove = -1;
        for (int i = 0; i < rules.arraySize; i++)
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                if (!DrawRule(rules.GetArrayElementAtIndex(i), Item.rules[i])) remove = i;
        if (remove >= 0) rules.DeleteArrayElementAtIndex(remove);
        if (!GUILayout.Button("Add rule", GUILayout.MaxWidth(160f))) return;
        // Not through the property: a grown array copies the last rule and would share its effects.
        serializedObject.ApplyModifiedProperties();
        Undo.RecordObject(Item, "Add item rule");
        Item.rules.Add(new ItemRule());
        EditorUtility.SetDirty(Item);
        serializedObject.Update();
    }

    /// <summary>False when the rule should be removed.</summary>
    static bool DrawRule(SerializedProperty property, ItemRule rule)
    {
        bool keep = true;
        SerializedProperty Field(string name) => property.FindPropertyRelative(name);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(rule.Describe(), EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Remove", GUILayout.Width(64f))) keep = false;
        }
        bool always = rule.when == PlayerEvent.Always;
        EditorGUILayout.PropertyField(Field("when"));
        if (!always) EditorGUILayout.PropertyField(Field("everyNth"), new GUIContent("Every Nth time"));
        EditorGUILayout.LabelField("If", EditorStyles.miniBoldLabel);
        PartListGUI.Draw(Field("conditions"), typeof(ItemCondition), "Condition", "Add condition");
        if (always && rule.conditions.Any(c => c is ChanceCondition))
            EditorGUILayout.HelpBox("A chance is rolled every frame here, so it will flicker. Use it with an event.", MessageType.Warning);
        EditorGUILayout.LabelField("Do", EditorStyles.miniBoldLabel);
        PartListGUI.Draw(Field("effects"), typeof(ItemEffect), "Effect", "Add effect");
        if (rule.HasLastingEffect && !always)
        {
            DrawDuration(Field("lasts"), "Lasts for");
            EditorGUILayout.PropertyField(Field("maxStacks"));
        }
        EditorGUILayout.PropertyField(Field("cooldown"));
        EditorGUILayout.PropertyField(Field("timesPerFloor"));
        return keep;
    }

    static void DrawDuration(SerializedProperty duration, string label)
    {
        var lifetime = duration.FindPropertyRelative("lifetime");
        EditorGUILayout.PropertyField(lifetime, new GUIContent(label));
        if (lifetime.intValue == (int)ItemLifetime.Seconds) EditorGUILayout.PropertyField(duration.FindPropertyRelative("seconds"));
        if (lifetime.intValue == (int)ItemLifetime.UntilEvent) EditorGUILayout.PropertyField(duration.FindPropertyRelative("until"));
    }

    void DrawPickup()
    {
        Title("In the world");
        if (pickup != null)
        {
            using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Pickup prefab", pickup, typeof(GameObject), false);
        }
        else if (GUILayout.Button("Make pickup prefab")) pickup = ItemPickupPrefabs.FindOrCreate(Item);
        EditorGUILayout.LabelField("Drop this item into a group of a desk's or tile's Object Spawn to make it appear there.", EditorStyles.wordWrappedMiniLabel);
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
}

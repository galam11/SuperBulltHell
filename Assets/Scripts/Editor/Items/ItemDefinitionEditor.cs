using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="ItemDefinition"/> (also shown inside the Item Builder): picture, story, how it is used and the effects,
/// added from a menu that lists every <see cref="ItemEffect"/> class. Says in words what the item will do. Where an item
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
        Title("Effects");
        DrawEffects();
        Title("Use");
        Fields("use");
        if (Item.HasLastingEffect)
        {
            Fields("lifetime");
            if (Item.lifetime == ItemLifetime.Seconds) Fields("seconds");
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
        else EditorGUILayout.HelpBox(Item.use == ItemUse.WithKey ? $"Pocket item, used with a key: {summary}" : $"When picked up: {summary}", MessageType.Info);
        var player = Application.isPlaying ? FindAnyObjectByType<PlayerItems>() : null;
        using (new EditorGUI.DisabledScope(player == null || !player.CanTake(Item)))
            if (GUILayout.Button(new GUIContent("Give to player", "While the game is playing."), GUILayout.Width(110))) player.Take(Item);
    }

    void DrawEffects()
    {
        var effects = serializedObject.FindProperty("effects");
        int remove = -1;
        for (int i = 0; i < effects.arraySize; i++)
        {
            var effect = effects.GetArrayElementAtIndex(i);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var value = effect.managedReferenceValue;
                    EditorGUILayout.LabelField(value != null ? MenuName(value.GetType()) : "Missing effect class", EditorStyles.boldLabel);
                    if (GUILayout.Button("Remove", GUILayout.Width(64f))) remove = i;
                }
                DrawFields(effect);
            }
        }
        if (remove >= 0) effects.DeleteArrayElementAtIndex(remove);

        if (!EditorGUILayout.DropdownButton(new GUIContent("Add effect"), FocusType.Passive)) return;
        var menu = new GenericMenu();
        foreach (var type in TypeCache.GetTypesDerivedFrom<ItemEffect>().Where(t => !t.IsAbstract).OrderBy(MenuName))
            menu.AddItem(new GUIContent(MenuName(type)), false, () => AddEffect(type));
        menu.ShowAsContext();
    }

    void AddEffect(Type type)
    {
        serializedObject.Update();
        var effects = serializedObject.FindProperty("effects");
        effects.arraySize++;
        effects.GetArrayElementAtIndex(effects.arraySize - 1).managedReferenceValue = Activator.CreateInstance(type);
        serializedObject.ApplyModifiedProperties();
    }

    static void DrawFields(SerializedProperty effect)
    {
        var field = effect.Copy();
        var end = effect.GetEndProperty();
        bool enter = true;
        while (field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end))
        {
            EditorGUILayout.PropertyField(field, true);
            enter = false;
        }
    }

    /// <summary>"StatEffect" is shown as "Stat".</summary>
    static string MenuName(Type type) => ObjectNames.NicifyVariableName(type.Name.Replace("Effect", ""));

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

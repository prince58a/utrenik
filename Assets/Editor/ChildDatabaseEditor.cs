using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChildDatabase))]
public sealed class ChildDatabaseEditor : Editor
{
    static readonly string[] Modes = { "Случайно", "Всегда чистая", "Всегда без сменки" };

    static readonly string[] CostumeModes = { "Всегда правильный", "Случайно", "Всегда с ошибкой" };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        Field("dailyLimit", "Детей за день");
        Field("shuffle", "Перемешивать");
        Field("animalCostumes", "Костюмы зверей");
        EditorGUILayout.Space();
        Percent("dirtyShoesChance", "Без сменки");
        Percent("wrongCostumeChance", "Ошибка в костюме");
        Percent("wrongVerseChance", "Ошибка в стихе");
        Percent("pocketChance", "Предмет в кармане");
        EditorGUILayout.HelpBox("Шансы для обуви и костюма действуют независимо в режиме «Случайно». После исправления костюм становится правильным, а недостающая сменка появляется в руках.", MessageType.Info);

        var profiles = serializedObject.FindProperty("profiles");
        EditorGUILayout.LabelField("Дети (" + profiles.arraySize + ")", EditorStyles.boldLabel);
        for (int i = 0; i < profiles.arraySize; i++)
        {
            var p = profiles.GetArrayElementAtIndex(i);
            var card = p.FindPropertyRelative("record");
            string name = card.FindPropertyRelative("firstName").stringValue + " " +
                          card.FindPropertyRelative("surname").stringValue;
            string costume = card.FindPropertyRelative("costume").stringValue;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    p.isExpanded = EditorGUILayout.Foldout(p.isExpanded, $"{i + 1}. {name} · {costume}", true);
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("↑", GUILayout.Width(24))) profiles.MoveArrayElement(i, i - 1);
                    using (new EditorGUI.DisabledScope(i == profiles.arraySize - 1))
                        if (GUILayout.Button("↓", GUILayout.Width(24))) profiles.MoveArrayElement(i, i + 1);
                    if (GUILayout.Button("−", GUILayout.Width(24)) &&
                        EditorUtility.DisplayDialog("Удалить запись?", name, "Удалить", "Отмена"))
                    {
                        profiles.DeleteArrayElementAtIndex(i);
                        break;
                    }
                }
                if (p.isExpanded) DrawProfile(p, card);
            }
        }
        if (GUILayout.Button("Добавить ребёнка"))
        {
            int i = profiles.arraySize++;
            var p = profiles.GetArrayElementAtIndex(i);
            p.boxedValue = new ChildProfile { record = new ChildRecord { age = 5, group = "Машинка" } };
            p.isExpanded = true;
        }
        serializedObject.ApplyModifiedProperties();
    }

    void Field(string name, string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label), true);

    void Percent(string name, string label)
    {
        var property = serializedObject.FindProperty(name);
        EditorGUI.BeginChangeCheck();
        float value = EditorGUILayout.Slider(label + ", %", property.floatValue * 100f, 0, 100);
        if (EditorGUI.EndChangeCheck()) property.floatValue = value / 100f;
    }

    static void DrawProfile(SerializedProperty p, SerializedProperty card)
    {
        void Line(string field, string label) =>
            EditorGUILayout.PropertyField(card.FindPropertyRelative(field), new GUIContent(label));
        Line("firstName", "Имя");
        Line("surname", "Фамилия");
        Line("age", "Возраст");
        Line("group", "Группа");
        Line("portrait", "Внешность");
        Line("costume", "Костюм");
        Line("poem", "Название стиха");
        Line("stanza", "Строка стиха");

        var mode = p.FindPropertyRelative("shoeMode");
        mode.enumValueIndex = EditorGUILayout.Popup("Обувь при входе", mode.enumValueIndex, Modes);
        var costume = p.FindPropertyRelative("costumeMode");
        costume.enumValueIndex = EditorGUILayout.Popup("Костюм при входе", costume.enumValueIndex, CostumeModes);

        EditorGUILayout.LabelField("Правильный костюм", EditorStyles.boldLabel);
        var clean = p.FindPropertyRelative("cleanSprite");
        var dirty = p.FindPropertyRelative("dirtySprite");
        var fixedShoes = p.FindPropertyRelative("withShoesSprite");
        DrawSprites(clean, dirty, fixedShoes);
        if (!clean.objectReferenceValue)
            EditorGUILayout.HelpBox("Без обычного спрайта ребёнок не участвует в игре.", MessageType.Warning);
        bool canBeDirty = mode.enumValueIndex != (int)ShoeMode.Чистая;
        if (canBeDirty && (!dirty.objectReferenceValue || !fixedShoes.objectReferenceValue))
            EditorGUILayout.HelpBox("Пока нет обоих вариантов, ребёнок приходит в чистой обуви.", MessageType.Warning);

        if (costume.enumValueIndex == (int)CostumeMode.Правильный) return;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Костюм с ошибкой", EditorStyles.boldLabel);
        var wrongClean = p.FindPropertyRelative("wrongCleanSprite");
        var wrongDirty = p.FindPropertyRelative("wrongDirtySprite");
        DrawSprites(wrongClean, wrongDirty, p.FindPropertyRelative("wrongWithShoesSprite"));
        if (!wrongClean.objectReferenceValue || wrongClean.objectReferenceValue == clean.objectReferenceValue ||
            (canBeDirty && (!wrongDirty.objectReferenceValue || wrongDirty.objectReferenceValue == dirty.objectReferenceValue)))
            EditorGUILayout.HelpBox("Если для выбранной обуви нет отдельного спрайта с ошибкой, костюм будет правильным.", MessageType.Warning);
    }

    static void DrawSprites(SerializedProperty clean, SerializedProperty dirty, SerializedProperty fixedShoes)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            SpriteSlot("Обычный", clean);
            SpriteSlot("Без сменки", dirty);
            SpriteSlot("Со сменкой", fixedShoes);
        }
        if (!clean.objectReferenceValue) return;
        if (GUILayout.Button("Подобрать пару по номеру обычного спрайта"))
        {
            if (TryPair((Sprite)clean.objectReferenceValue, out var a, out var b))
            {
                dirty.objectReferenceValue = a;
                fixedShoes.objectReferenceValue = b;
            }
            else EditorUtility.DisplayDialog("Пара не найдена",
                "Нужны два листа в той же папке и одинаковый номер после подчёркивания. Можно назначить спрайты вручную.", "ОК");
        }
    }

    static void SpriteSlot(string label, SerializedProperty field)
    {
        using (new EditorGUILayout.VerticalScope())
        {
            GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel);
            var rect = GUILayoutUtility.GetRect(64, 80, GUILayout.ExpandWidth(true));
            field.objectReferenceValue = EditorGUI.ObjectField(rect, field.objectReferenceValue, typeof(Sprite), false);
        }
    }

    // Resolve the sheets only when the author asks. Runtime uses serialized references.
    public static bool TryPair(Sprite clean, out Sprite dirty, out Sprite withShoes)
    {
        dirty = withShoes = null;
        int split = clean.name.LastIndexOf('_');
        if (split < 0 || !int.TryParse(clean.name.Substring(split + 1), out int index)) return false;
        string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(clean)).Replace('\\', '/');
        var files = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath).Where(path => Path.GetDirectoryName(path).Replace('\\', '/') == folder).ToArray();
        Sprite Find(string sheet)
        {
            var path = files.FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).Normalize() == sheet);
            return path == null ? null : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .FirstOrDefault(x => x.name.EndsWith("_" + index, StringComparison.Ordinal));
        }
        dirty = Find("дети грязнульки");
        withShoes = Find("дети в грязной обуви со сменкой в руках");
        return dirty && withShoes;
    }
}

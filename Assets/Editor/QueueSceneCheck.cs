using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class QueueSceneCheck
{
    [MenuItem("Утренник/Проверить сцену очереди")]
    public static void Check()
    {
        var queue = UnityEngine.Object.FindAnyObjectByType<VisitQueue>();
        if (!queue || !queue.room || !queue.hall || !queue.view || !queue.deskPoint ||
            !queue.player || queue.player.queue != queue || !queue.player.body ||
            !queue.exitPoint || !queue.lookPoint || !queue.hall.viewPoint || !queue.database ||
            !queue.crowd || !queue.crowd.murmur || !queue.crowd.cry)
            throw new InvalidOperationException("Откройте Queue и проверьте ссылки на сцену в VisitQueue.");

        var ui = UnityEngine.Object.FindAnyObjectByType<QueueCanvas>();
        if (!ui || ui.queue != queue || !ui.GetComponent<Canvas>() ||
            !UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>())
            throw new InvalidOperationException("Проверьте Canvas и EventSystem в сцене Queue.");

        int capacity = queue.database.profiles.Length;
        if (queue.database.dailyLimit > 0) capacity = Math.Min(capacity, queue.database.dailyLimit);
        CheckSlots(queue.figures, queue.room.transform, capacity);
        CheckSlots(queue.hall.places, queue.hall.transform, capacity);
        foreach (PocketItem item in Enum.GetValues(typeof(PocketItem)))
            if (!queue.icons.Get(item)) Debug.LogWarning("Нет значка для предмета " + item, queue);
        Debug.Log("Проверка очереди пройдена. Мест в очереди и в зале достаточно.", queue);
    }

    [MenuItem("Утренник/Обновить спрайты в сцене")]
    public static void RefreshSprites()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Check();
        var queue = UnityEngine.Object.FindAnyObjectByType<VisitQueue>();
        var profiles = queue.database.profiles;
        UpdatePlaces(queue.figures, profiles, 2f);
        UpdatePlaces(queue.hall.places, profiles, 1.8f);
    }

    static void UpdatePlaces(SpriteRenderer[] figures, ChildProfile[] profiles, float height)
    {
        for (int i = 0; i < figures.Length; i++)
        {
            var figure = figures[i];
            var sprite = i < profiles.Length ? profiles[i]?.normal?.sprite : null;
            Undo.RecordObjects(new UnityEngine.Object[] { figure, figure.transform }, "Обновить спрайты");
            figure.sprite = sprite;
            if (sprite) Classroom.Fit(figure, height);
            PrefabUtility.RecordPrefabInstancePropertyModifications(figure);
            PrefabUtility.RecordPrefabInstancePropertyModifications(figure.transform);
        }
    }

    static void CheckSlots(SpriteRenderer[] figures, Transform room, int capacity)
    {
        if (figures.Length < capacity || figures.Any(f => !f || !f.transform.parent ||
            !f.transform.IsChildOf(room) || f.transform.parent == room) ||
            figures.Select(f => f.transform.parent).Distinct().Count() != figures.Length)
            throw new InvalidOperationException(room.name + " — нужны отдельные места со спрайтами. Минимум " + capacity);
    }
}

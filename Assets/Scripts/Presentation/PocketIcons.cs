using UnityEngine;
public enum PocketItem { Конфета, Чупик, Нож, Бомба, Игрушка, Бумажки, Сопля, Сабля, Пистолет, Вертолёт, БПЛА, Граната, Гномик, ИгрушечнаяСабля }

[System.Serializable]
public class PocketIcons
{
    [System.Serializable]
    public struct Entry
    {
        public PocketItem item;
        public Texture2D texture;
    }

    public Entry[] entries;

    public Texture2D Get(PocketItem item)
    {
        foreach (var entry in entries)
            if (entry.item == item) return entry.texture;
        return null;
    }
}

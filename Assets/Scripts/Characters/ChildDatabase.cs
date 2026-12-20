using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum ShoeMode { Случайно, Чистая, БезСменки }
public enum CostumeMode { Правильный, Случайно, СОшибкой }

[Serializable]
public class ChildProfile
{
    public ChildRecord record = new ChildRecord();
    public ShoeMode shoeMode;
    public Sprite cleanSprite, dirtySprite, withShoesSprite;
    public CostumeMode costumeMode;
    public Sprite wrongCleanSprite, wrongDirtySprite, wrongWithShoesSprite;

    public bool CanArriveDirty => dirtySprite && withShoesSprite;

    public bool RollDirty(System.Random rng, float chance)
    {
        if (!CanArriveDirty || shoeMode == ShoeMode.Чистая) return false;
        return shoeMode == ShoeMode.БезСменки || rng.NextDouble() < chance;
    }

    public bool RollCostumeError(System.Random rng, float chance, Child child)
    {
        if (costumeMode == CostumeMode.Правильный) return false;
        var variant = SelectSprite(child, wrongCleanSprite, wrongDirtySprite, wrongWithShoesSprite);
        if (!variant || variant == SelectSprite(child, cleanSprite, dirtySprite, withShoesSprite)) return false;
        return costumeMode == CostumeMode.СОшибкой || rng.NextDouble() < chance;
    }

    static Sprite SelectSprite(Child child, Sprite clean, Sprite dirty, Sprite withShoes)
    {
        if (child.shoes != Shoes.Уличная) return clean;
        return child.hasShoeBag ? withShoes : dirty;
    }

    public Sprite SpriteFor(Child child)
    {
        if (child.hasCostumeError)
        {
            var variant = SelectSprite(child, wrongCleanSprite, wrongDirtySprite, wrongWithShoesSprite);
            if (variant) return variant;
        }
        var sprite = SelectSprite(child, cleanSprite, dirtySprite, withShoesSprite);
        return sprite ? sprite : cleanSprite;
    }
}

public enum CostumeDay { Все, Звери, Остальные }

[CreateAssetMenu(menuName="Утренник/База детей")]
public class ChildDatabase : ScriptableObject
{
    [Min(1), Tooltip("Не больше числа мест в очереди и в зале. Повторные визиты не учитываются.")]
    public int dailyLimit = 2;
    public bool shuffle = true;
    public string[] animalCostumes = { "Заяц", "Тигр", "Лиса", "Волк", "Поросёнок" };
    [FormerlySerializedAs("alternateChance"), Range(0, 1)]
    public float dirtyShoesChance = .5f;
    [Range(0, 1)] public float wrongCostumeChance = .5f;
    [Range(0, 1)] public float wrongVerseChance = .2f;
    [Range(0, 1)] public float pocketChance = .5f;
    public ChildProfile[] profiles = Array.Empty<ChildProfile>();

    public List<(ChildRecord record, Child child, ChildProfile profile)> Roll(System.Random rng, CostumeDay theme = CostumeDay.Все)
    {
        var list = new List<(ChildRecord, Child, ChildProfile)>();
        var pool = new List<ChildProfile>();
        foreach (var p in profiles)
        {
            if (p?.record == null || !p.cleanSprite)
            {
                Debug.LogWarning("В базе детей пропущена запись без обычного спрайта. " + p?.record?.firstName, this);
                continue;
            }
            bool animal = Array.IndexOf(animalCostumes, p.record.costume) >= 0;
            if (theme == CostumeDay.Звери && !animal || theme == CostumeDay.Остальные && animal) continue;
            pool.Add(p);
        }
        if(shuffle) for(int i=pool.Count-1;i>0;i--)
        {
            int j=rng.Next(i+1);
            var tmp=pool[i]; pool[i]=pool[j]; pool[j]=tmp;
        }
        var items=(PocketItem[])Enum.GetValues(typeof(PocketItem));
        PocketItem[] Pocket() => rng.NextDouble()<pocketChance ? new[]{items[rng.Next(items.Length)]} : Array.Empty<PocketItem>();
        foreach(var p in pool)
        {
            if(dailyLimit>0 && list.Count>=dailyLimit) break;
            var r=p.record.Copy();
            var kid = new Child
            {
                card = r.Copy(), spokenTitle = r.poem, left = Pocket(), right = Pocket(),
                outfit = r.costume, parts = Admission.Required(r.costume), appearance = r.portrait,
                shoes = p.RollDirty(rng, dirtyShoesChance) ? Shoes.Уличная : Shoes.Тапочки
            };
            kid.hasCostumeError = p.RollCostumeError(rng, wrongCostumeChance, kid);
            if(rng.NextDouble()<wrongVerseChance)
            {
                var other=pool.FindAll(x=>!string.IsNullOrWhiteSpace(x.record.poem) && x.record.poem!=r.poem);
                kid.spokenTitle=other.Count==0 ? (r.poem=="Метель" ? "Зима" : "Метель") : other[rng.Next(other.Count)].record.poem;
            }
            list.Add((r, kid, p));
        }
        return list;
    }
}

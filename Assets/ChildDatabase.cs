using System;
using UnityEngine;

[Serializable]
public class ChildLook
{
    public Sprite sprite;
    public string outfit;
    public Parts parts;
    public Shoes shoes;
    public bool hasShoeBag;
    public string appearance;
    public void Apply(Child child)
    {
        child.outfit=outfit;
        child.parts=parts;
        child.shoes=shoes;
        child.hasShoeBag=hasShoeBag;
        child.appearance=appearance;
    }
}

[Serializable]
public class ChildProfile
{
    public ChildRecord record;
    public ChildLook normal;
    public ChildLook[] alternatives=Array.Empty<ChildLook>();

    public ChildLook Pick(System.Random rng,float chance)
    {
        if(rng.NextDouble()>=chance || alternatives==null) return normal;
        int n=0;
        var selected=normal;
        foreach(var look in alternatives)
            if(look!=null && look.sprite && rng.Next(++n)==0) selected=look;
        return selected;
    }
}

public enum CostumeDay { Все, Звери, Остальные }

[CreateAssetMenu(menuName="Утренник/База детей")]
public class ChildDatabase : ScriptableObject
{
    public ChildProfile[] profiles=Array.Empty<ChildProfile>();
    [Range(0,1)] public float alternateChance=.5f;
    [Tooltip("Вероятность назвать другой стих"), Range(0,1)] public float wrongVerseChance=.2f;
    [Range(0,1)] public float pocketChance=.5f;
    [Min(1), Tooltip("Число разных детей на день без учёта повторных визитов")]
    public int dailyLimit=2;
    public bool shuffle=true;
    public string[] animalCostumes={"Заяц","Тигр"};

    public System.Collections.Generic.List<(ChildRecord record,Child child,ChildLook look,ChildLook normal)> Roll(System.Random rng, CostumeDay theme=CostumeDay.Все)
    {
        var list=new System.Collections.Generic.List<(ChildRecord,Child,ChildLook,ChildLook)>();
        var pool=new System.Collections.Generic.List<ChildProfile>();
        foreach(var p in profiles)
        {
            if(p?.record==null || p.normal==null || !p.normal.sprite ||
               p.normal.shoes==Shoes.Уличная || p.normal.outfit!=p.record.costume ||
               p.normal.parts!=Admission.Required(p.record.costume) || p.normal.appearance!=p.record.portrait)
            {
                Debug.LogWarning("Пропущена запись без корректного базового спрайта: "+p?.record?.firstName);
                continue;
            }
            bool animal=Array.IndexOf(animalCostumes,p.record.costume)>=0;
            if(theme==CostumeDay.Звери && !animal || theme==CostumeDay.Остальные && animal) continue;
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
            var look=p.Pick(rng,alternateChance);
            var kid=new Child{card=r.Copy(),spokenTitle=r.poem,left=Pocket(),right=Pocket()};
            look.Apply(kid);
            if(rng.NextDouble()<wrongVerseChance)
            {
                var other=pool.FindAll(x=>!string.IsNullOrWhiteSpace(x.record.poem) && x.record.poem!=r.poem);
                kid.spokenTitle=other.Count==0 ? (r.poem=="Метель" ? "Зима" : "Метель") : other[rng.Next(other.Count)].record.poem;
            }
            list.Add((r,kid,look,p.normal));
        }
        return list;
    }
}




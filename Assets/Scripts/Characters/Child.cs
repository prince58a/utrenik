using System;
[Serializable]
public class Child
{
    public ChildRecord card;
    public string appearance, outfit, spokenTitle;
    public PocketItem[] left=Array.Empty<PocketItem>(), right=Array.Empty<PocketItem>();
    public Parts parts;
    public bool hasCostumeError;
    public Shoes shoes;
    public bool hasShoeBag;
    public bool NeedsChange => shoes == Shoes.Уличная && !hasShoeBag;

    public bool IsForbidden(PocketItem item, PocketItem[] extraBans, CostumePermission[] permissions)
    {
        if (item is PocketItem.Нож or PocketItem.Бомба or PocketItem.Пистолет
            or PocketItem.Граната or PocketItem.БПЛА or PocketItem.Сабля)
            return true;
        if (Array.IndexOf(extraBans, item) >= 0) return true;
        bool restricted=false;
        foreach(var rule in permissions)
        {
            if(rule.item!=item) continue;
            restricted=true;
            if(rule.costume==outfit) return false;
        }
        return restricted;
    }

    public bool HasForbiddenItem(PocketItem[] extraBans, CostumePermission[] permissions)
    {
        bool Banned(PocketItem item) => IsForbidden(item,extraBans,permissions);
        return Array.Exists(left,Banned) || Array.Exists(right,Banned);
    }
}

[Serializable]
public struct CostumePermission
{
    public PocketItem item;
    public string costume;
    public static CostumePermission[] Defaults() => Array.Empty<CostumePermission>();
}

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

    public bool HasForbiddenItem(PocketItem[] extraBans, CostumePermission[] permissions)
    {
        bool Banned(PocketItem item)
        {
            if(item==PocketItem.Сабля || Array.IndexOf(extraBans,item)>=0) return true;
            bool restricted=false;
            foreach(var rule in permissions)
            {
                if(rule.item!=item) continue;
                restricted=true;
                if(rule.costume==outfit) return false;
            }
            return restricted;
        }
        return Array.Exists(left,Banned) || Array.Exists(right,Banned);
    }
}

[Serializable]
public struct CostumePermission
{
    public PocketItem item;
    public string costume;
    public static CostumePermission[] Defaults() => new[]{
        new CostumePermission { item=PocketItem.ИгрушечнаяСабля, costume="Пират" }
    };
}

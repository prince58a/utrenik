using System;

[Serializable]
public class ChildRecord
{
    public int age;
    public string firstName, surname, group, portrait, costume, poem, stanza;
    public ChildRecord Copy() => (ChildRecord)MemberwiseClone();
    public string Summary => $"{firstName} {surname}, {age} лет, гр. {group}\nФото: {portrait} | Костюм: {costume}\nСтих: «{poem}»";
}

[Flags]
public enum Parts
{
    Нет = 0, Уши = 1, Хвост = 2, Полоски = 4, Когти = 8, Треуголка = 16,
    ЗаячьиУши = 32, ЛисийХвост = 64, Пятачок = 128, Корона = 256, Маска = 512
}
public enum Shoes { Уличная, Тапочки, Носки }
public class Admission
{
    public ChildRecord[] journal;
    public Child[] visitors;
    public string[] allowedGroups = { "Клубничка", "Машинка" };
    public string[] returnGroups = { "Клубничка" };
    public bool requireTail;
    public static Parts Required(string costume) => costume switch
    {
        "Пират" => Parts.Треуголка,
        "Заяц" => Parts.Уши | Parts.Хвост,
        "Снежинка" => Parts.Корона,
        "Спанч-Боб" => Parts.Маска,
        "Лисичка" => Parts.Уши | Parts.Хвост | Parts.ЛисийХвост,
        "Волк" => Parts.Уши | Parts.Хвост | Parts.Когти,
        "Хрюшка" => Parts.Уши | Parts.Хвост | Parts.Пятачок,
        "Тигр" => Parts.Уши | Parts.Хвост | Parts.Полоски | Parts.Когти,
        _ => Parts.Уши | Parts.Хвост | Parts.Полоски | Parts.Когти
    };

    public Admission(int count)
    {
        journal = new ChildRecord[count];
        visitors = new Child[count];
    }
    [Flags]
    public enum Issue { Нет=0, Имя=1, Группа=2, Внешность=4, Костюм=8, Обувь=16, Стих=32, Карманы=64, Хвост=128, Возраст=256 }
    public PocketItem[] forbidden=Array.Empty<PocketItem>();
    public CostumePermission[] permissions=CostumePermission.Defaults();

    public Issue Check(int i)
    {
        var r=journal[i];
        var v=visitors[i];
        var c=v.card;
        Issue issues=Issue.Нет;
        if(c.age!=r.age) issues |= Issue.Возраст;
        if(c.firstName!=r.firstName || c.surname!=r.surname) issues |= Issue.Имя;
        if(c.group!=r.group || Array.IndexOf(allowedGroups,r.group)<0) issues |= Issue.Группа;
        if(c.portrait!=r.portrait || v.appearance!=r.portrait) issues |= Issue.Внешность;
        if(c.costume!=r.costume || v.outfit!=r.costume || v.parts!=Required(r.costume)) issues |= Issue.Костюм;
        if(requireTail && (v.parts & Parts.Хвост)==0) issues |= Issue.Хвост;
        if(v.shoes==Shoes.Уличная) issues |= Issue.Обувь;
        if(v.spokenTitle!=r.poem) issues |= Issue.Стих;
        if(v.HasForbiddenItem(forbidden,permissions)) issues |= Issue.Карманы;
        return issues;
    }
    public enum Decision { Admit, Return, Reject }
    public Decision Evaluate(int id, Issue issues)
    {

        if(issues==Issue.Нет) return Decision.Admit;
        var kid=visitors[id];
        var record=journal[id];
        // One missing tail can fail both the costume and the special rule.
        if((issues & Issue.Хвост)!=0 && kid.outfit==record.costume &&
           kid.card.costume==record.costume && (kid.parts | Parts.Хвост)==Required(record.costume))
            issues &= ~Issue.Костюм;
        int flags=(int)issues;
        if((flags & (flags-1))!=0) return Decision.Reject;
        switch(issues)
        {
            case Issue.Стих: return Decision.Return;
            case Issue.Обувь: return kid.hasShoeBag ? Decision.Return : Decision.Reject;
            case Issue.Костюм:
            case Issue.Хвост:
                return Array.IndexOf(returnGroups,record.group)>=0 ? Decision.Return : Decision.Reject;
            default: return Decision.Reject;
        }
    }

    public void Repair(int i)
    {
        var v=visitors[i];
        var r=journal[i];
        v.parts=Required(r.costume);
        v.outfit=v.card.costume=r.costume;
        if(v.shoes==Shoes.Уличная && v.hasShoeBag)
        {
            v.shoes=Shoes.Тапочки;
            v.hasShoeBag=false;
        }
        v.spokenTitle=r.poem;
        v.card.poem=r.poem;

    }
}










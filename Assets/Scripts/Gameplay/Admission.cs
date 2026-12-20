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
public enum Parts { Нет = 0, Уши = 1, Хвост = 2, Полоски = 4, Когти = 8, Треуголка = 16, Корона = 32 }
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
        "Тигр" => Parts.Уши | Parts.Хвост | Parts.Полоски | Parts.Когти,
        "Заяц" or "Лиса" or "Волк" or "Поросёнок" => Parts.Уши | Parts.Хвост,
        "Пират" => Parts.Треуголка,
        "Снегурочка" => Parts.Корона,
        _ => Parts.Нет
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
        if (v.hasCostumeError || c.costume != r.costume || v.outfit != r.costume || v.parts != Required(r.costume))
            issues |= Issue.Костюм;
        if(requireTail && (v.parts & Parts.Хвост)==0) issues |= Issue.Хвост;
        if(v.NeedsChange) issues |= Issue.Обувь;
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
        if((issues & Issue.Хвост)!=0 && !kid.hasCostumeError && kid.outfit==record.costume &&
           kid.card.costume==record.costume && (kid.parts | Parts.Хвост)==Required(record.costume))
            issues &= ~Issue.Костюм;
        int flags=(int)issues;
        if((flags & (flags-1))!=0) return Decision.Reject;
        switch(issues)
        {
            case Issue.Стих:
            case Issue.Обувь:
                return Decision.Return;
            case Issue.Костюм:
            case Issue.Хвост:
                return Array.IndexOf(returnGroups,record.group)>=0 ? Decision.Return : Decision.Reject;
            default: return Decision.Reject;
        }
    }

    // Capture the reasons before a return visit can change the child's state.
    public string Explain(int id, Issue issues)
    {
        var r = journal[id];
        var v = visitors[id];
        var reasons = new System.Collections.Generic.List<string>();
        bool Has(Issue issue) => (issues & issue) != 0;
        if (issues == Issue.Нет) return "Все проверки пройдены.";
        if (Has(Issue.Имя)) reasons.Add("Имя или фамилия не совпадает с журналом");
        if (Has(Issue.Возраст)) reasons.Add($"Возраст в карточке {v.card.age}, в журнале {r.age}");
        if (Has(Issue.Группа)) reasons.Add(v.card.group != r.group
            ? $"Группа в карточке «{v.card.group}», в журнале «{r.group}»"
            : $"Группа «{r.group}» сегодня не допущена");
        if (Has(Issue.Внешность)) reasons.Add("Внешность или фото не совпадает с журналом");
        if (Has(Issue.Костюм))
        {
            var missing = Required(r.costume) & ~v.parts;
            if (v.outfit != r.costume || v.card.costume != r.costume)
                reasons.Add($"Костюм не совпадает с журналом, нужен «{r.costume}»");
            else if (missing != Parts.Нет)
                reasons.Add($"Не хватает деталей костюма «{r.costume}» — {missing}");
            else reasons.Add($"Ошибка в костюме «{r.costume}»");
        }
        if (Has(Issue.Хвост) && (!Has(Issue.Костюм) || (Required(r.costume) & Parts.Хвост)==0))
            reasons.Add("Нет обязательного хвоста");
        if (Has(Issue.Обувь)) reasons.Add("Уличная обувь, сменки с собой нет");
        if (Has(Issue.Стих)) reasons.Add($"Стих «{v.spokenTitle}» вместо «{r.poem}»");
        if (Has(Issue.Карманы))
        {
            void CheckPocket(PocketItem[] items, string side)
            {
                foreach (var item in items)
                    if (v.IsForbidden(item, forbidden, permissions))
                        reasons.Add($"В {side} кармане запрещённый предмет — " +
                            (item == PocketItem.ИгрушечнаяСабля ? "игрушечная сабля" : item.ToString().ToLowerInvariant()));
            }
            CheckPocket(v.left,"левом");
            CheckPocket(v.right,"правом");
        }
        return string.Join(". ",reasons)+".";
    }

    public void Repair(int i)
    {
        var v=visitors[i];
        var r=journal[i];
        v.hasCostumeError = false;
        v.parts=Required(r.costume);
        v.outfit=v.card.costume=r.costume;
        // При повторном визите ребёнок приносит сменку в руках.
        if (v.NeedsChange) v.hasShoeBag = true;
        v.spokenTitle=r.poem;
        v.card.poem=r.poem;
    }
}

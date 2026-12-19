using System;
using Issue = Admission.Issue;

public sealed class JournalChecks
{
    static readonly Issue[] order = {
        Issue.Имя, Issue.Возраст, Issue.Группа, Issue.Внешность,
        Issue.Костюм, Issue.Обувь, Issue.Стих, Issue.Карманы, Issue.Хвост
    };

    public int Count { get; }
    public Issue this[int index] => index>=0 && index<Count ? order[index] : throw new ArgumentOutOfRangeException();
    public JournalChecks(bool requireTail) => Count = requireTail ? order.Length : order.Length-1;

    public string Label(int index)
    {
        switch(this[index])
        {
            case Issue.Имя: return "Имя и фамилия";
            case Issue.Обувь: return "Сменная обувь";
            case Issue.Стих: return "Стихотворение";
            case Issue.Хвост: return "Особое условие — хвост";
            default: return this[index].ToString();
        }
    }
    Issue marked;
    public bool IsMarked(int index) => (marked & this[index])!=0;
    public void Set(int index,bool value)
    {
        if(value) marked |= this[index];
        else marked &= ~this[index];
    }

    public bool Reviewed { get; private set; }
    public void Open() => Reviewed=true;
    public void BeginReturnVisit()
    {

        Reviewed=false;
    }
    public Issue Mistakes(Issue violations)
    {
        Issue result=Issue.Нет;
        for(int i=0;i<Count;i++)
            if(IsMarked(i)==((violations & this[i])!=0)) result|=this[i];
        return result;
    }
}


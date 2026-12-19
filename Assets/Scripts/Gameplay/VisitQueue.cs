using UnityEngine;

public class VisitQueue : MonoBehaviour
{
    [Header("Сцена")]
    public GameObject room;
    public Classroom hall;
    [Header("Вступление")]
    public bool showOpening = true;
    [Tooltip("Префаб заведующей с опорой у ног. Если пусто, используется квадрат.")]
    public GameObject directorPrefab;
    public DeskPlayer player;
    public Camera view;
    public Transform lookPoint;
    public QueueSound crowd;
    public PocketIcons icons;

    [Header("Очередь")]
    public ChildDatabase database;
    [Tooltip("Спрайты дочерних объектов. Движется родитель каждого спрайта.")]
    public SpriteRenderer[] figures;
    Transform[] children;
    public Transform deskPoint, exitPoint;
    [Min(0.1f)] public float speed = 3;
    public enum Phase { Approaching, Checking, Leaving, Done }
    public Phase State { get; private set; }
    public int Index { get; private set; }

    public InspectionClock Clock { get; } = new InspectionClock();
    public bool InspectionPaused => State == Phase.Checking && !player.Seated;

    public bool InHall { get; private set; }
    float transition;
    public float Fade => Mathf.Clamp01(1.25f - 2.5f * Mathf.Abs(transition - .5f));
    public bool Transitioning => transition>0 && transition<1;
    public void AdvanceRoom(float dt)
    {
        if(State!=Phase.Done || hall.Entering || Clock.Lost || decisions.Count==0 || transition>=1) return;
        if(transition==0){
            player.EndShift();
            DayFinale.CompletedDay=Today;
        }
        transition=Mathf.Min(1,transition+dt);
        if(transition<.5f || InHall) return;
        room.SetActive(false);
        hall.gameObject.SetActive(true);
        InHall=true;
        view.orthographic=false;
        view.fieldOfView=60;
        view.transform.SetPositionAndRotation(hall.viewPoint.position, hall.viewPoint.rotation);
    }
    bool admitted;

    void Update()
    {
        Tick(Time.unscaledDeltaTime);
        AdvanceRoom(Time.unscaledDeltaTime);
        crowd?.Fade(State==Phase.Done?0:Clock.Intensity,Time.unscaledDeltaTime);
        if(State==Phase.Done && !loadingFinale && Clock.Lost){
            player.EndShift();
            loadingFinale=true;
            DayFinale.CompletedDay=Today;
            ScoreDay();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Finale");
        }
    }

    public void Tick(float dt)
    {
        hall.Tick(dt, speed, view.transform);
        if (Index >= children.Length) { State = Phase.Done; return; }
        if (State == Phase.Done) return;
        if (State == Phase.Checking)
        {
            if (InspectionPaused) return;
            Clock.Advance(dt);
            if(Clock.Lost) State=Phase.Done;
            return;
        }
        bool leaving = State == Phase.Leaving;
        if (leaving && admitted)
        {
            int id = ids[Index];
            hall.Admit(figures[id].sprite, day.journal[id].firstName, children[Index].position);
            admitted = false;
            FinishVisit();
            return;
        }
        for (int i = Index; i < children.Length; i++)
        {
            Vector3 goal = leaving && i == Index ? exitPoint.position :
                deskPoint.position + deskPoint.forward * ((i - Index) * 2);
            children[i].position = Vector3.MoveTowards(children[i].position, goal, speed * dt);
        }
        if (!leaving)
        {
            if (children[Index].position == deskPoint.position) State = Phase.Checking;
            return;
        }
        if (children[Index].position != exitPoint.position) return;
        FinishVisit();
    }

    void FinishVisit()
    {
        children[Index].gameObject.SetActive(false);
        if (retry) ReturnToLine();
        Index++;
        State = Index == children.Length ? Phase.Done : Phase.Approaching;
    }

    Admission day;
    int[] ids;
    readonly System.Collections.Generic.Dictionary<ChildRecord,JournalChecks> marks = new System.Collections.Generic.Dictionary<ChildRecord,JournalChecks>();

    public JournalChecks ChecksFor(ChildRecord record) => marks[record];
    public bool CanDecide => State == Phase.Checking && day != null && player.AtDesk;

    public ChildRecord CurrentRecord => State == Phase.Checking ? day.journal[ids[Index]] : null;
    public Child CurrentChild => State == Phase.Checking ? day.visitors[ids[Index]] : null;

    public System.Collections.Generic.IReadOnlyList<ChildRecord> DailyJournal { get; private set; }
    bool retry;
    readonly System.Collections.Generic.List<bool> decisions=new System.Collections.Generic.List<bool>();
    [Min(0)] public int allowedErrors=2;
    bool loadingFinale;
    public void ScoreDay()
    {
        if(State!=Phase.Done) return;
        DayFinale.SetResult(decisions.FindAll(correct=>!correct).Count,allowedErrors,Clock.Lost);
    }
    public CostumeDay firstDay=CostumeDay.Звери;
    public CostumeDay Today { get; private set; }
    public string ThemeLabel => Today==CostumeDay.Звери ? "Сегодня только звери" : Today==CostumeDay.Остальные ? "Сегодня все, кроме зверей" : "Сегодня все костюмы";
    public CostumePermission[] costumePermissions=CostumePermission.Defaults();
    public PocketItem[] forbiddenItems=System.Array.Empty<PocketItem>();
    public string[] allowedGroups={"Клубничка","Машинка"};
    public string[] returnGroups={"Клубничка"};

    public Admission Day => day;
    ChildLook[] normalLooks;
    void Start()
    {
        if (!player || !room || !hall || !hall.viewPoint || !view || !lookPoint || !deskPoint || !exitPoint ||
            !database || !crowd || !crowd.murmur || !crowd.cry)
        {
            Debug.LogError("Проверьте ссылки на объекты сцены в VisitQueue.", this);
            enabled = false;
            return;
        }
        room.SetActive(true);
        Today=DayFinale.TakeDay(firstDay);
        var roster=database.Roll(new System.Random(),Today);
        if (roster.Count > figures.Length || roster.Count > hall.places.Length ||
            System.Array.Exists(figures, f => !f || !f.transform.parent) || System.Array.Exists(hall.places, f => !f || !f.transform.parent))
        {
            Debug.LogError("Для каждого ребёнка нужны места в очереди и в зале.", this);
            enabled = false;
            return;
        }

        bool opening = showOpening && OpeningSequence.Available && roster.Count > 0;
        if (opening)
        {
            int bunny = roster.FindIndex(entry => entry.record.costume == "Заяц");
            if (bunny > 0) (roster[0], roster[bunny]) = (roster[bunny], roster[0]);
        }
        hall.Prepare();
        children = new Transform[roster.Count];
        for (int i = 0; i < figures.Length; i++)
        {
            var slot = figures[i].transform.parent;
            slot.gameObject.SetActive(i < roster.Count);
            if (i < roster.Count) children[i] = slot;
        }

        day=new Admission(roster.Count);
        normalLooks=new ChildLook[roster.Count];
        repairedSprites=new Sprite[roster.Count];
        ids=new int[roster.Count];
        for(int i=0;i<roster.Count;i++){
            var entry=roster[i];
            ids[i]=i;
            day.journal[i]=entry.record;
            marks.Add(entry.record,new JournalChecks(false));
            day.visitors[i]=entry.child;
            normalLooks[i]=entry.normal;
            SetFigure(i, entry.look.sprite);
            repairedSprites[i]=entry.normal.sprite;
        }
        var entries=(ChildRecord[])day.journal.Clone();
        System.Array.Sort(entries,(a,b)=>{
            int order=string.Compare(a.surname,b.surname,System.StringComparison.OrdinalIgnoreCase);
            return order!=0 ? order : string.Compare(a.firstName,b.firstName,System.StringComparison.OrdinalIgnoreCase);
        });
        DailyJournal=System.Array.AsReadOnly(entries);
        if(roster.Count==0) State=Phase.Done;
        if (opening) new GameObject("Вступление").AddComponent<OpeningSequence>().Begin(this);
        else crowd.Begin();
    }

    void ReturnToLine()
    {
        int id=ids[Index];
        var before=day.Check(id);
        var kid=day.visitors[id];
        bool changeLook=(before&(Admission.Issue.Обувь|Admission.Issue.Костюм|Admission.Issue.Хвост))!=0;
        day.Repair(id);
        if(changeLook) normalLooks[id].Apply(kid);
        else repairedSprites[id]=figures[id].sprite;
        SetFigure(id, repairedSprites[id]);
        var child=children[Index];
        int n=children.Length;
        System.Array.Resize(ref children,n+1);
        System.Array.Resize(ref ids,n+1);
        children[n]=child;
        ids[n]=id;
        child.position=deskPoint.position+deskPoint.forward*Mathf.Max(3,2*(n-Index));
        child.gameObject.SetActive(true);
        retry=false;
    }

    public void Decide(Admission.Decision choice)
    {
        if (!CanDecide) return;
        day.forbidden=forbiddenItems;
        day.permissions=costumePermissions;
        day.allowedGroups=allowedGroups;
        day.returnGroups=returnGroups;

        var problems=day.Check(ids[Index]);
        var expected=day.Evaluate(ids[Index],problems);
        decisions.Add(choice==expected);
        admitted=choice==Admission.Decision.Admit;
        retry=choice==Admission.Decision.Return;
        Clock.Settle();
        State = Phase.Leaving;
    }

    Sprite[] repairedSprites;

    void SetFigure(int id, Sprite sprite)
    {
        var figure = figures[id];
        figure.sprite = sprite;
        Classroom.Fit(figure, 2f);
    }

    void LateUpdate()
    {
        if (InHall || ids == null) return;
        for (int i = 0; i < figures.Length; i++)
        {
            var figure = figures[i];
            figure.enabled = !player.Seated || (Index < ids.Length && ids[Index] == i);
            if (!figure.enabled) continue;
            var slot = figure.transform.parent;
            var forward = Vector3.ProjectOnPlane(slot.position - view.transform.position, Vector3.up);
            if (forward.sqrMagnitude > .001f) slot.rotation = Quaternion.LookRotation(forward);
        }
    }
}

using UnityEngine;

public class VisitQueue : MonoBehaviour
{
    public Transform[] children;
    public Transform deskPoint, exitPoint;
    [Min(0.1f)] public float speed = 3;
    public enum Phase { Approaching, Checking, Leaving, Done }
    public Phase State { get; private set; }
    public int Index { get; private set; }

    public AudioClip murmurClip,cryClip;
    QueueSound crowd;
    public InspectionClock Clock { get; } = new InspectionClock();

    Classroom room,hall;
    public bool InHall { get; private set; }
    float transition;
    bool Transitioning => transition>0 && transition<1;
    public void AdvanceRoom(float dt)
    {
        if(State!=Phase.Done || Clock.Lost || decisions.Count==0 || transition>=1) return;
        if(transition==0){
            ToDesk();
            inspecting=false;
            journalOpen=false;
            DayFinale.CompletedDay=Today;
        }
        transition=Mathf.Min(1,transition+dt);
        if(transition<.5f || InHall) return;
        room.gameObject.SetActive(false);
        hall.gameObject.SetActive(true);
        InHall=true;
        view.orthographic=false;
        view.fieldOfView=60;
        view.transform.SetPositionAndRotation(hall.transform.position+new Vector3(0,1.65f,0),Quaternion.Euler(0,180,0));
    }
    bool looking,dragging,admitted;
    float yaw,pitch;
    [Range(.2f,10f)] public float lookSpeed=3;

    void ReadLook()
    {
        if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)){
            ToDesk();
            return;
        }
        if(Input.GetMouseButtonDown(1)){
            dragging=true;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        if(dragging && Input.GetMouseButton(1)){
            Turn(Input.GetAxisRaw("Mouse X")*lookSpeed,-Input.GetAxisRaw("Mouse Y")*lookSpeed);
        } else if(dragging) ReleaseMouse();
    }

    public void Turn(float horizontal,float vertical)
    {
        if(!looking){ yaw=0; pitch=5; looking=true; }
        yaw=(yaw+horizontal)%360;
        pitch=Mathf.Clamp(pitch+vertical,-65,65);
    }

    void ReleaseMouse(){
        if(!dragging) return;
        dragging=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }
    void OnApplicationFocus(bool focused){ if(!focused) ReleaseMouse(); }
    void OnDisable()=>ReleaseMouse();
    public void ToDesk(){ ReleaseMouse(); looking=false; }

    void Update()
    {
        if(State!=Phase.Done) ReadLook();
        Tick(Time.unscaledDeltaTime);
        AdvanceRoom(Time.unscaledDeltaTime);
        crowd?.Fade(State==Phase.Done?0:Clock.Intensity,Time.unscaledDeltaTime);
        if(State==Phase.Done && !loadingFinale && Clock.Lost){
            ToDesk();
            loadingFinale=true;
            DayFinale.CompletedDay=Today;
            ScoreDay();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Finale");
        }
    }

    public void Tick(float dt)
    {
        if (Index >= children.Length) { State = Phase.Done; return; }
        if (State == Phase.Done) return;
        if (State == Phase.Checking)
        {
            Clock.Advance(dt);
            if(Clock.Lost) State=Phase.Done;
            return;
        }
        bool leaving = State == Phase.Leaving;
        for (int i = Index; i < children.Length; i++)
        {
            Vector3 goal = leaving && i == Index ? exitPoint.position :
                deskPoint.position + Vector3.forward * ((i - Index) * 2);
            children[i].position = Vector3.MoveTowards(children[i].position, goal, speed * dt);
        }
        if (!leaving)
        {
            if (children[Index].position == deskPoint.position) State = Phase.Checking;
            return;
        }
        if (children[Index].position != exitPoint.position) return;
        if(admitted && hall){
            int id=ids[Index];
            hall.Admit(figures[id].sprite,day.journal[id].firstName);
            admitted=false;
        }
        children[Index].gameObject.SetActive(false);
        if (retry) ReturnToLine();
        Index++;
        State = Index == children.Length ? Phase.Done : Phase.Approaching;
    }

    public void Finish()
    {
        if (State == Phase.Checking && (day==null || CanDecide)) { Clock.Settle(); inspecting=false; State = Phase.Leaving; }
    }

    Admission day;
    int[] ids;
    readonly System.Collections.Generic.Dictionary<ChildRecord,JournalChecks> marks = new System.Collections.Generic.Dictionary<ChildRecord,JournalChecks>();
    ChildRecord selected;
    public JournalChecks ChecksFor(ChildRecord record) => marks[record];
    public bool CanDecide => State==Phase.Checking && day!=null && marks[day.journal[ids[Index]]].Reviewed;

    void DrawMark(JournalChecks sheet,int i)
    {
        bool current=sheet.IsMarked(i);
        string text=sheet.Label(i);
        var rect=GUILayoutUtility.GetRect(new GUIContent(text),GUI.skin.label,GUILayout.ExpandWidth(true));
        if(GUI.Button(rect,text,GUI.skin.label) && GUI.enabled) sheet.Set(i,!current);
        if(sheet.IsMarked(i)){
            float width=Mathf.Min(rect.width,GUI.skin.label.CalcSize(new GUIContent(text)).x);
            GUI.DrawTexture(new Rect(rect.x,rect.center.y-1,width,2),Texture2D.whiteTexture);
        }
    }

    void DrawJournal()
    {
        journalScroll=GUILayout.BeginScrollView(journalScroll);
        if(DailyJournal.Count==0) GUILayout.Label("Сегодня никого не ждём");
        foreach(var entry in DailyJournal)
        {
            if(GUILayout.Button(entry.surname+" "+entry.firstName+" · "+entry.group))
                selected=selected==entry ? null : entry;
            if(selected!=entry) continue;
            GUILayout.Label(entry.Summary,GUI.skin.box);
            var sheet=marks[entry];
            bool editable=State==Phase.Checking && entry==day.journal[ids[Index]];
            bool wasEnabled=GUI.enabled;
            if(editable) sheet.Open();
            GUI.enabled=editable;
            for(int i=0;i<sheet.Count;i++)
            {
                DrawMark(sheet,i);
            }
            GUI.enabled=wasEnabled;
        }
        GUILayout.EndScrollView();
    }

    bool journalOpen=true;
    float PanelWidth => Mathf.Min(440,Screen.width*.48f);
    float PanelEdge => PanelWidth+16;
    Vector2 journalScroll;
    public System.Collections.Generic.IReadOnlyList<ChildRecord> DailyJournal { get; private set; }
    bool heard, retry;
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
    string ThemeLabel => Today==CostumeDay.Звери ? "Сегодня только звери" : Today==CostumeDay.Остальные ? "Сегодня все, кроме зверей" : "Сегодня все костюмы";
    public CostumePermission[] costumePermissions=CostumePermission.Defaults();
    public PocketItem[] forbiddenItems=System.Array.Empty<PocketItem>();
    public string[] allowedGroups={"Клубничка","Машинка"};
    public string[] returnGroups={"Клубничка"};


    public ChildDatabase database;
    public Admission Day => day;
    ChildLook[] normalLooks;
    void Start()
    {
        if(!database) database=Resources.Load<ChildDatabase>("Children");
        if(!database) { Debug.LogError("Не найдена база детей"); enabled=false; return; }
        Today=DayFinale.TakeDay(firstDay);
        var roster=database.Roll(new System.Random(),Today);
        day=new Admission(roster.Count);
        normalLooks=new ChildLook[roster.Count];
        initialSprites=new Sprite[roster.Count];
        repairedSprites=new Sprite[roster.Count];
        ids=new int[roster.Count];
        for(int i=roster.Count;i<children.Length;i++) children[i].gameObject.SetActive(false);
        System.Array.Resize(ref children,roster.Count);
        for(int i=0;i<roster.Count;i++){
            var entry=roster[i];
            ids[i]=i;
            day.journal[i]=entry.record;
            marks.Add(entry.record,new JournalChecks(false));
            day.visitors[i]=entry.child;
            normalLooks[i]=entry.normal;
            initialSprites[i]=entry.look.sprite;
            repairedSprites[i]=entry.normal.sprite;
            if(!children[i]) children[i]=new GameObject(entry.record.firstName).transform;
            children[i].position=deskPoint.position+Vector3.forward*(3+2*i);
        }
        var entries=(ChildRecord[])day.journal.Clone();
        System.Array.Sort(entries,(a,b)=>{
            int order=string.Compare(a.surname,b.surname,System.StringComparison.OrdinalIgnoreCase);
            return order!=0 ? order : string.Compare(a.firstName,b.firstName,System.StringComparison.OrdinalIgnoreCase);
        });
        DailyJournal=System.Array.AsReadOnly(entries);
        if(roster.Count==0) State=Phase.Done;
        room=new GameObject("Приёмная").AddComponent<Classroom>();
        room.Build(false);
        hall=new GameObject("Зал утренника").AddComponent<Classroom>();
        hall.transform.position=Vector3.right*24;
        hall.Build(true);
        hall.gameObject.SetActive(false);
        PrepareView();
        if(Application.isPlaying) crowd=new QueueSound(gameObject,murmurClip,cryClip);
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
        marks[day.journal[id]].BeginReturnVisit();
        SetFigure(id,repairedSprites);
        var child=children[Index];
        int n=children.Length;
        System.Array.Resize(ref children,n+1);
        System.Array.Resize(ref ids,n+1);
        children[n]=child;
        ids[n]=id;
        child.position=deskPoint.position+Vector3.forward*Mathf.Max(3,2*(n-Index));
        child.gameObject.SetActive(true);
        retry=false;
    }

    void Decide(int choice)
    {
        if(!CanDecide) return;
        selected=null;
        day.forbidden=forbiddenItems;
        day.permissions=costumePermissions;
        day.allowedGroups=allowedGroups;
        day.returnGroups=returnGroups;

        var problems=day.Check(ids[Index]);
        int expected=(int)day.Evaluate(ids[Index],problems);
        decisions.Add(choice==expected);
        admitted=choice==(int)Admission.Decision.Admit;
        retry=choice==(int)Admission.Decision.Return;
        heard=false;
        Finish();
    }


    Sprite[] initialSprites, repairedSprites;
    Camera view;
    bool pockets;
    readonly System.Collections.Generic.Dictionary<PocketItem,Texture2D> icons=new System.Collections.Generic.Dictionary<PocketItem,Texture2D>();

    public void InspectPockets(bool active)
    {
        if(active && State==Phase.Checking) pockets=true;
        inspecting=active && State==Phase.Checking;
    }

    void DrawPocket(PocketItem[] items, int side)
    {
        var anchor=view.WorldToScreenPoint(deskPoint.position+new Vector3(side*.27f,-.34f,0));
        float center=(Screen.width+PanelEdge)*.5f;
        float w=Mathf.Min((Screen.width-PanelEdge)*.45f,Screen.height*.42f);
        float h=Mathf.Min(Screen.height*.58f,220);
        float x=Mathf.Clamp(anchor.x-w/2,side<0?PanelEdge+4:center+4,side<0?center-w-4:Screen.width-w-4);
        float y=Mathf.Max(48,Screen.height-anchor.y-h/2);
        GUI.Box(new Rect(x,y,w,h),side<0?"Левый карман":"Правый карман");
        if(items.Length==0) GUI.Box(new Rect(x+4,y+h/2-12,w-8,24),"Пусто");
        for(int i=0;i<items.Length;i++)
        {
            var item=items[i];
            if(!icons.TryGetValue(item,out var icon)) icons[item]=icon=PocketIcons.Create(item);
            float step=(h-25)/items.Length;
            float top=y+22+i*step;
            GUI.DrawTexture(new Rect(x+5,top+2,w-10,step-24),icon,ScaleMode.ScaleToFit);
            GUI.Box(new Rect(x+4,top+step-21,w-8,21),item==PocketItem.ИгрушечнаяСабля?"Игрушечная сабля":item.ToString());
        }
    }

    bool inspecting;
    float zoom;
    SpriteRenderer[] figures;


    void PrepareView()
    {
        view=Camera.main;
        view.orthographic=true;
        view.nearClipPlane=.02f;
        view.transform.rotation=Quaternion.identity;
        figures=new SpriteRenderer[children.Length];
        for(int i=0;i<children.Length;i++)
        {
            var mesh=children[i].GetComponent<MeshRenderer>();
            if(mesh) mesh.enabled=false;
            var figure=new GameObject("Цельный спрайт").AddComponent<SpriteRenderer>();
            figure.transform.SetParent(children[i],false);
            figures[i]=figure;
            SetFigure(i,initialSprites);
        }
        FrameView(0);
    }

    void SetFigure(int id,Sprite[] source)
    {
        Sprite sprite=source!=null && id<source.Length ? source[id] : null;

        var figure=figures[id];
        figure.sprite=sprite;
        float scale=2f/sprite.bounds.size.y;
        figure.transform.localScale=Vector3.one*scale;
        figure.transform.localPosition=-sprite.bounds.center*scale;
    }

    void OnDestroy()
    {
        crowd?.Dispose();
        foreach(var icon in icons.Values) Destroy(icon);

    }

    public void InspectShoes(bool active)
    {
        if(active) pockets=false;
        inspecting=active && State==Phase.Checking;
    }

    void LateUpdate() => FrameView(Time.deltaTime);
    public void FrameView(float dt)
    {
        if(!view || InHall) return;
        view.orthographic=!looking;
        if(looking){
            view.fieldOfView=70;
            view.transform.SetPositionAndRotation(new Vector3(0,1.45f,-2.6f),Quaternion.Euler(pitch,yaw,0));
            for(int i=0;i<figures.Length;i++) figures[i].enabled=Index<ids.Length && ids[Index]==i;
            return;
        }
        view.transform.rotation=Quaternion.identity;
        zoom=Mathf.MoveTowards(zoom,inspecting?1:0,dt*3);
        if(zoom==0) pockets=false;
        float t=Mathf.SmoothStep(0,1,zoom);
        float aspect=Mathf.Max(.1f,view.aspect);
        float freeAspect=aspect*Mathf.Max(.1f,1-PanelEdge/Screen.width);
        float size=Mathf.Lerp(Mathf.Max(1.35f,.78f/freeAspect),Mathf.Max(.49f,.74f/freeAspect),t);
        view.orthographicSize=size;
        view.transform.position=deskPoint.position+new Vector3(-size*aspect*PanelEdge/Screen.width,(pockets?-.34f:-.66f)*t,-.35f);
        for(int i=0;i<figures.Length;i++) figures[i].enabled=Index<ids.Length && ids[Index]==i;
        if(Index>=ids.Length) return;
        var f=figures[ids[Index]];
        float distance=Mathf.Max(0,children[Index].position.z-deskPoint.position.z);
        float scale=2f/(f.sprite.bounds.size.y*(1+distance*.22f));
        f.transform.localScale=Vector3.one*scale;
        f.transform.localPosition=-f.sprite.bounds.center*scale;
    }
 
    void OnGUI()
    {
        if(day==null || Clock.Lost) return;
        if(Transitioning){
            var old=GUI.color;
            GUI.color=new Color(0,0,0,Mathf.Clamp01(1.25f-2.5f*Mathf.Abs(transition-.5f)));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=old;
            return;
        }
        if(InHall) return;
        if(State==Phase.Checking){
            int remaining=(int)System.Math.Ceiling(Clock.Remaining);
            GUI.Box(new Rect(Screen.width-188,8,180,48),$"Проверка: {remaining} с\nДолг: {Clock.Debt:0.0} / 60 с");
        }
        if(looking){
            GUI.Box(new Rect(8,8,300,30),"ПКМ — осмотр   •   Пробел — к столу");
            if(!dragging && GUI.Button(new Rect(8,44,154,32),"Вернуться к столу")) ToDesk();
            return;
        }
        GUI.Box(new Rect(Screen.width-212,62,204,26),"Зажмите ПКМ для осмотра");
        if(inspecting || zoom>0)
        {
            if(pockets && inspecting && zoom>=.98f)
            {
                var kid=day.visitors[ids[Index]];
                DrawPocket(kid.left,-1);
                DrawPocket(kid.right,1);
            }
            if(GUI.Button(new Rect(PanelEdge,10,110,34),"Назад")) inspecting=false;
        }
        GUILayout.BeginArea(new Rect(8,8,PanelWidth,Screen.height-16),GUI.skin.box);
        GUILayout.Label(ThemeLabel);
        if(DailyJournal.Count==0){
            GUILayout.Label("В базе нет детей для этого дня");
            if(GUILayout.Button("Все костюмы")){
                DayFinale.StartMixedDay();
            }
            GUILayout.EndArea();
            return;
        }
        if(GUILayout.Button(journalOpen?"Закрыть журнал":"Журнал на сегодня ("+DailyJournal.Count+")"))
            journalOpen=!journalOpen;

        GUILayout.Label("Исправление костюма: "+string.Join(", ",returnGroups));

        if(Index>=children.Length) GUILayout.Label("Очередь закончилась");
        else if(State!=Phase.Checking) GUILayout.Label(State==Phase.Leaving?"Уходит":"Подходит");
        else
        {
            int id=ids[Index];
            var v=day.visitors[id];

            GUILayout.Label("Карточка   •   "+v.card.Summary);
            GUILayout.Label($"{v.appearance} | {v.outfit}: {v.parts}");
            if(GUILayout.Button(inspecting && !pockets?"Закончить осмотр обуви":"Осмотреть обувь")) InspectShoes(!inspecting || pockets);
            if(heard) GUILayout.Label(v.card.firstName+" говорит: «"+v.spokenTitle+"»");
            else if(GUILayout.Button("Как называется твой стих?")) heard=true;
            if(GUILayout.Button(inspecting && pockets?"Закончить осмотр карманов":"Осмотреть карманы")) InspectPockets(!inspecting || !pockets);
            if(!CanDecide) GUILayout.Label("Откройте запись ребёнка в журнале");
            bool wasEnabled=GUI.enabled;
            GUI.enabled=CanDecide;
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Допустить")) Decide(0);
            if(GUILayout.Button("На исправление")) Decide(1);
            if(GUILayout.Button("Отказать")) Decide(2);
            GUILayout.EndHorizontal();
            GUI.enabled=wasEnabled;
        }
        if(journalOpen) DrawJournal();
        GUILayout.EndArea();
    }
}



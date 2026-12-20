using UnityEngine;
using System.Collections.Generic;

// Runs on its own temporary root. The gameplay camera is returned to DeskPlayer on exit.
public sealed class OpeningSequence : MonoBehaviour
{
    static bool shown;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() => shown = false;
    public static bool Available => !shown;
    const float End = 60.5f;
    static readonly float[] cues = {4,9.45f,17,22.7f,29,34.6f,41.4f,42.8f,46.7f,54.05f};
    static readonly string[] lines = {
        "Ой, спасибо вам огромное, что согласились подменить! Прямо гора с плеч.",
        "А то Нина Петровна сегодня опять не вышла. И телефон, как назло, не берёт.",
        "Так, смотрите. Через полчаса начинаем. Родителей пока в зал не пускаем.",
        "Ребятишки будут подходить к вам по одному. Проверьте у каждого костюм и послушайте стишок.",
        "Здесь у нас всё расписано. Кто кем выступает, кому какой стишок достался.",
        "Если всё правильно, пропускайте в зал. Если что-то не так, отправляйте обратно в группу.",
        "И ещё...",
        "Вы уж постарайтесь никого лишнего не пропустить.",
        "У нас и так подарков впритык.",
        "Здравствуйте! А можно я первый?",
    };
    readonly AudioClip[] voice = new AudioClip[lines.Length];
    readonly List<Material> materials = new List<Material>();
    readonly List<Transform> door = new List<Transform>();
    VisitQueue queue;
    Camera cam;
    QueueCanvas hud;
    GameObject darkness;
    Transform guest;
    SpriteRenderer actor;
    Sprite back, front;
    Vector3 start;
    AudioSource speech, music;
    float time;
    int line = -1;
    readonly Vector3 hinge = new Vector3(.8736f,0,3.744f);

    Material Paint(Color color)
    {
        var m = new Material(Shader.Find("Standard")) { color = color };
        m.SetFloat("_Glossiness",.12f);
        materials.Add(m);
        return m;
    }

    Transform Box(string label, Vector3 p, Vector3 size, Material mat)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.GetComponent<Collider>().enabled=false;
        o.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        o.name=label; o.transform.SetParent(transform,false);
        o.transform.position=p; o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=mat;
        return o.transform;
    }

    AudioSource Sound(AudioClip clip,float volume)
    {
        var a=gameObject.AddComponent<AudioSource>();
        a.playOnAwake=false; a.volume=volume; a.clip=clip;
        if(clip && Application.isPlaying)a.Play();
        return a;
    }

    public void Begin(VisitQueue q)
    {
        shown=true;
        queue=q; cam=q.view;
        hud=FindAnyObjectByType<QueueCanvas>();
        if(hud)hud.gameObject.SetActive(false);
        q.enabled=false; q.player.enabled=false;
        q.player.body.gameObject.SetActive(false);
        guest=q.figures[0].transform.parent;
        start=guest.position;
        for(int i=0;i<q.figures.Length;i++)q.figures[i].enabled=false;
        var set=GameObject.Find("Садик • Location");
        if(set) foreach(Transform part in set.transform)
        {
            if(part.name.StartsWith("Дверь • открывание"))door.Add(part);
            if(part.name=="Бездна"){darkness=part.gameObject;darkness.SetActive(false);}
        }
        Corridor();
        back=Resources.Load<Sprite>("Opening/Back_vospitatel");
        front=Resources.Load<Sprite>("Opening/Front_vospitatel");
        actor=new GameObject("Заведующая").AddComponent<SpriteRenderer>();
        actor.transform.SetParent(transform,false);
        actor.sharedMaterial=q.figures[0].sharedMaterial;
        actor.transform.localScale=Vector3.one*(1.82f/back.bounds.size.y);
        // Original voice files skip number 6.
        for(int i=0;i<voice.Length;i++)
            voice[i]=Resources.Load<AudioClip>("Opening/"+(i<6?i:i+1));
        speech=Sound(null,.96f);
        music=Sound(Resources.Load<AudioClip>("Opening/Snow"),GameSettings.Music * .25f);
        music.loop=true;
        Sound(Resources.Load<AudioClip>("Opening/Foley"),.8f);
        Sound(q.crowd.murmur.clip,.085f).loop=true;
        Pose(0);
    }

    void Corridor()
    {
        var wall=Paint(new Color(.93f,.825f,.64f));
        var teal=Paint(new Color(.19f,.425f,.38f));
        var wood=Paint(new Color(.42f,.23f,.13f));
        var paper=Paint(new Color(1,.96f,.82f));
        var red=Paint(new Color(.73f,.105f,.09f));
        var gold=Paint(new Color(.98f,.65f,.18f));
        Box("Пол",new Vector3(1.56f,-.055f,9),new Vector3(3.5f,.1f,10.5f),wood);
        Box("Потолок",new Vector3(1.56f,3.11f,9.1f),new Vector3(3.5f,.14f,10),wall);
        Box("Наличник",new Vector3(1.56f,2.79f,4.08f),new Vector3(3.14f,.66f,.05f),wall);
        foreach(int sign in new[]{-1,1})
            Box("Наличник",new Vector3(1.56f+sign*1.16f,1.28f,4.08f),new Vector3(.81f,2.56f,.05f),wall);
        Box("Торец",new Vector3(1.56f,1.5f,14),new Vector3(3.5f,3.2f,.1f),teal);
        for(int side=-1;side<=1;side+=2)
        {
            float x=1.56f+side*1.59f;
            Box("Стена",new Vector3(x,1.5f,9),new Vector3(.13f,3.2f,10),wall);
            Box("Панель",new Vector3(x-side*.07f,.57f,9),new Vector3(.07f,1.14f,10),teal);
            Box("Рейка",new Vector3(x-side*.08f,1.14f,9),new Vector3(.1f,.055f,10),wood);
            for(int i=0;i<6;i++)
            {
                float z=4.86f+i*1.53f;
                Box("Рисунок",new Vector3(x-side*.09f,1.76f,z),new Vector3(.035f,.86f,.68f),paper);
                var m=queue.figures[0].sharedMaterial;
                var sprite=queue.database.profiles[i%queue.database.profiles.Length].cleanSprite;
                var art=new GameObject("Карнавал").AddComponent<SpriteRenderer>();
                art.transform.SetParent(transform);art.sprite=sprite;art.sharedMaterial=m;
                art.transform.position=new Vector3(x-side*.12f,1.76f,z);
                art.transform.rotation=Quaternion.Euler(0,side*90,0);
                art.transform.localScale=Vector3.one*.72f/sprite.bounds.size.y;
                for(int k=0;k<3;k++)
                    Box("Снежинка",new Vector3(x-side*.125f,2.06f,z+.75f),new Vector3(.025f,.35f,.029f),paper).rotation=Quaternion.Euler(60*k,0,0);
            }
        }
        for(int j=0;j<4;j++)
        for(int i=-6;i<=6;i++)
            Box("Гирлянда",new Vector3(1.56f+i*.24f,2.5f+i*i*.011f,5+j*2.5f),
                new Vector3(.19f,.21f,.017f),new[]{red,gold,teal}[(i+6+j)%3]).rotation=Quaternion.Euler(0,0,45);
        Box("Программа",new Vector3(.07f,1.315f,-5.09f),new Vector3(.56f,.011f,.72f),paper);
        for(int i=0;i<7;i++)
            Box("Строка",new Vector3(.04f,1.322f,-4.84f-i*.073f),new Vector3(i==0?.39f:.29f,.003f,i==0?.029f:.009f),i==0?red:teal);
    }

    static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    void Shot(Vector3 eye,Vector3 target,float lens)
    {
        cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=lens;
    }

    void Door(float open)
    {
        var rot=Quaternion.Euler(0,-91.1f*(1-open),0);
        foreach(var part in door) part.SetPositionAndRotation(hinge-rot*hinge,rot);
    }

    public void Pose(float t)
    {
        time=t;
        float walk=Ease(t,3,15), enter=Ease(t,17.1f,22.8f);
        Door(Ease(t,14.9f,16.6f)-Ease(t,48.4f,49.5f)+Ease(t,53.1f,54.2f));
        Vector3 a=new Vector3(1.55f,0,10.45f-5.72f*walk);
        a=Vector3.Lerp(a,new Vector3(1.8f,0,-2.65f),Ease(t,16.15f,22.2f));
        if(t>=23)a=new Vector3(3.41f,0,-3.83f);
        if(t>=29)a=new Vector3(.525f,0,-3.72f);
        if(t>=41)a=Vector3.Lerp(new Vector3(1.58f,0,-.6f),new Vector3(1.6f,0,3.58f),Ease(t,41,43.8f));
        a=Vector3.Lerp(a,new Vector3(1.62f,0,5.18f),Ease(t,47.5f,48.85f));
        actor.gameObject.SetActive(t<49.5f);
        float bob=(t<15||t>16.6f&&t<22.5f||t>41&&t<43.8f)?Mathf.Sin(t*11)*.035f:0;
        actor.transform.position=a+Vector3.up*Mathf.Abs(bob);
        actor.sprite=t<23 || (t>=41 && t<43.5f) || t>=47.5f ? back : front;
        guest.position=Vector3.Lerp(start,new Vector3(1.35f,1,3.02f),Ease(t,53.6f,55.05f));
        queue.figures[0].enabled=t>=53.6f;
        if(t<23)
        {
            var eye=new Vector3(1.54f,1.64f+bob*.55f,13.1f-6.17f*walk);
            eye=Vector3.Lerp(eye,new Vector3(1.43f,1.72f,-.58f),enter);
            Shot(eye,new Vector3(1.58f,1.35f,eye.z-2.6f),65);
        }
        else if(t<29)
        {
            float u=Ease(t,23,28.7f);
            Shot(Vector3.Lerp(new Vector3(2.65f,1.65f,-5.83f),new Vector3(5.26f,1.65f,-5.48f),u),
                Vector3.Lerp(new Vector3(5,1.35f,-5.12f),new Vector3(7.32f,1.68f,8.26f),u),64);
        }
        else if(t<41)
        {
            float u=Ease(t,29,35);
            Shot(Vector3.Lerp(new Vector3(.11f,2.43f,-6.3f),new Vector3(-.24f,1.99f,-6.84f),u),
                Vector3.Lerp(new Vector3(-.12f,1.32f,-5.08f),new Vector3(-.04f,1.5f,-4.75f),u),53);
        }
        else if(t<50)
        {
            float u=Ease(t,41,44.5f);
            Shot(new Vector3(1.36f,1.64f,-3.28f+3.43f*u),new Vector3(1.57f,1.27f,3.52f),53f-15*u);
        }
        else if(t<53)Shot(queue.lookPoint.position,new Vector3(1.55f,1.29f,3.8f),55);
        else Shot(new Vector3(1.58f,1.5f,-.39f),new Vector3(1.53f,1.15f,3.68f),45);
        actor.transform.forward=Vector3.ProjectOnPlane(actor.transform.position-cam.transform.position,Vector3.up).normalized;
        guest.forward=Vector3.ProjectOnPlane(guest.position-cam.transform.position,Vector3.up).normalized;
        music.volume=GameSettings.Music*.25f*(1-Ease(t,48.5f,57.5f));
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape)||time>=End){Finish();return;}
        Pose(time+Time.unscaledDeltaTime);
        if(line+1<cues.Length&&time>=cues[line+1])
        {
            line++;
            speech.pitch=line==voice.Length-1?1.28f:.98f;
            if(voice[line])speech.PlayOneShot(voice[line]);
        }
    }

    public void Finish()
    {
        if(!queue)return;
        Door(1);
        if(darkness)darkness.SetActive(true);
        if(time<53.6f)guest.position=start;
        queue.figures[0].enabled=true;
        guest.rotation=Quaternion.identity;
        queue.player.body.gameObject.SetActive(true);
        cam.transform.SetPositionAndRotation(queue.lookPoint.position,queue.lookPoint.rotation);
        cam.fieldOfView=queue.player.fieldOfView;
        if(hud)hud.gameObject.SetActive(true);
        queue.player.enabled=true; queue.enabled=true;
        queue.crowd.Begin();
        queue=null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        foreach(var m in materials)if(m)Destroy(m);
    }

    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.color;
        float w=Screen.width,h=Screen.height,u=Mathf.Min(w/1280f,h/720f);
        void Fill(float y,float height,float alpha)
        {
            GUI.color=new Color(.02f,.026f,.04f,alpha);
            GUI.DrawTexture(new Rect(0,y,w,height),Texture2D.whiteTexture);
        }
        void Label(string text,float y,float size,Color color)
        {
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(size*u),wordWrap=true};
            GUI.color=color;style.normal.textColor=Color.white;
            GUI.Label(new Rect(w*.06f,y*h-52*u,w*.88f,104*u),text,style);
        }
        float black=Mathf.Max(1-Ease(time,3.1f,4.25f),Ease(time,56.2f,56.9f));
        foreach(float cut in cuts)black=Mathf.Max(black,1-Mathf.Abs(time-cut)*3.6f);
        Fill(0,h,black); Fill(0,.062f*h,1);Fill(.938f*h,.062f*h,1);
        Color cream=new Color(1,.92f,.73f);
        if(time<3.85f)
        {
            cream.a=Ease(time,0,.65f)*(1-Ease(time,3,3.8f));
            Label("Детский сад № 17 «Солнышко»",.46f,32,cream);
            Label("30 декабря 1998 года     •     09:30",.536f,22,cream);
        }
        if(time>56.5f)
        {
            cream.a=Ease(time,56.5f,57.32f)*(1-Ease(time,59.65f,60.5f));
            Label("У Т Р Е Н Н И К",.49f,73,cream);
        }
        if(line>=0 && time<cues[line]+(voice[line]?voice[line].length/speech.pitch+.18f:3.5f))
        {
            Fill(.777f*h,.16f*h,.82f);
            Label(lines[line],.854f,27,Color.white);
        }
        if(time<56.2f)Label("ESC   ·   ПРОПУСТИТЬ",.968f,15,new Color(.8f,.8f,.8f));
        GUI.color=old;
    }
    static readonly float[] cuts={23,29,41,50,53};
}

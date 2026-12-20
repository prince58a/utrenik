using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public sealed class HallEnding : MonoBehaviour
{
    readonly List<SpriteRenderer> kids = new List<SpriteRenderer>();
    readonly List<Material> materials = new List<Material>();
    Camera cam;
    SpriteRenderer director;
    Sprite front;
    AudioSource song, crying;
    HallTelevision tv;
    Light glow, sun;
    Material bulbs;
    float time, duration, sunlight;
    bool won, late, switchedOff;
    Vector3 screen;
    static float Ease(float value,float start,float end) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,value));

    public void Begin(VisitQueue q)
    {
        won = DayFinale.Won;
        late = DayFinale.TimedOut;
        duration = won ? 14 : late ? 10 : 12;
        cam = q.view;
        cam.orthographic = false;
        tv = q.hall.television;
        screen = tv ? tv.ScreenCenter :
            new Vector3(9.1f,1.45f,8.4f);
        foreach (var place in q.hall.places)
        {
            if (!late && place.enabled && place.gameObject.activeInHierarchy && place.sprite)
                AddChild(won ? place.sprite : q.hall.CryingFace(place.sprite),place.sharedMaterial);
            place.enabled = false;
        }
        foreach (var figure in q.figures) figure.enabled = false;

        if (!late)
        {
            director = new GameObject("Заведующая").AddComponent<SpriteRenderer>();
            director.transform.SetParent(transform);
            director.sharedMaterial = q.figures[0].sharedMaterial;
            front = Resources.Load<Sprite>("Opening/Front_vospitatel");
            director.sprite = Resources.Load<Sprite>("Opening/Back_vospitatel");
            director.transform.localScale = Vector3.one * (1.98f/front.bounds.size.y);
        }

        var lights = GameObject.Find("Гирлянда и шары · Огоньки");
        if (lights && lights.TryGetComponent<MeshRenderer>(out var renderer))
        {
            bulbs = renderer.material;
            materials.Add(bulbs);
            bulbs.EnableKeyword("_EMISSION");
        }
        sun = RenderSettings.sun;
        if (!sun)
            foreach (var light in FindObjectsByType<Light>())
                if (light.type == LightType.Directional) { sun = light; break; }
        if (sun) sunlight = sun.intensity;
        glow = new GameObject("Свет у ёлки").AddComponent<Light>();
        glow.transform.SetParent(transform);
        glow.transform.position = new Vector3(6.65f,2,6.55f);
        glow.type = LightType.Point;
        glow.range = 5;
        glow.color = new Color(1,.61f,.21f);

        song = gameObject.AddComponent<AudioSource>();
        song.clip = Resources.Load<AudioClip>(won ? "Opening/Snow" : "QueueMusic");
        song.volume = 0;
        if (!late) song.Play();
        if (!won && !late)
        {
            crying = gameObject.AddComponent<AudioSource>();
            crying.clip = q.crowd.cry.clip;
            crying.volume = .42f;
            crying.PlayDelayed(2.7f);
        }
        if (won) Confetti();
        Pose();
    }

    void AddChild(Sprite sprite,Material material)
    {
        var child = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        child.transform.SetParent(transform);
        child.sprite = sprite;
        child.sharedMaterial = material;
        kids.Add(child);
    }

    void Confetti()
    {
        var colors = new[]{Color.red,Color.yellow,Color.cyan,Color.white,new Color(1,.38f,.65f)};
        var random = new System.Random(17);
        foreach (var color in colors)
        {
            var mat = new Material(Shader.Find("Standard")) { color = color };
            materials.Add(mat);
            for (int j=0;j<22;j++)
            {
                var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(paper.GetComponent<Collider>());
                paper.name = "Конфетти";
                paper.transform.SetParent(transform);
                paper.transform.localScale = new Vector3(.044f,.075f,.004f);
                var r = paper.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                scraps.Add((paper.transform,new Vector3(4.9f+5.8f*(float)random.NextDouble(),
                    (float)random.NextDouble()*4,3.4f+3.8f*(float)random.NextDouble())));
            }
        }
    }
    readonly List<(Transform paper,Vector3 origin)> scraps = new List<(Transform,Vector3)>();

    void Update()
    {
        time += Time.unscaledDeltaTime;
        if (time >= duration || Input.GetKeyDown(KeyCode.Escape))
        {
            enabled = false;
            SceneManager.LoadScene("Finale");
            return;
        }
        Pose();
    }

    void Pose()
    {
        float t = time;
        float arrive = Ease(t,0,5);
        float close = Ease(t,5, duration-1);
        Vector3 eye = Vector3.Lerp(new Vector3(5.05f,1.64f,-5.5f),new Vector3(8,1.58f,1.35f),arrive);
        Vector3 target = Vector3.Lerp(new Vector3(7.4f,1.52f,7.5f),new Vector3(7.65f,1.45f,6.9f),arrive);
        if (late)
        {
            eye = Vector3.Lerp(eye,new Vector3(7.8f,.92f,5.65f),close);
            target = Vector3.Lerp(target,new Vector3(6.68f,.47f,7.38f),close);
        }
        else
        {
            target = Vector3.Lerp(target,new Vector3(8.12f,1.38f,4.85f),close);
            eye += new Vector3(.1f,0,won ? .7f : .3f)*close;
        }
        cam.transform.position = eye;
        cam.transform.LookAt(target);
        cam.fieldOfView = 59-8*arrive-(won ? 8 : 12)*close;

        float dim = won ? 0 : late ? 1 : Ease(t,1.8f,4.8f);
        float pulse = won ? .75f+.25f*Mathf.Sin(t*6) :
            late ? (Mathf.Repeat(t,2.75f)<.14f ? .63f : .025f) : 1-dim;
        if (sun) sun.intensity = sunlight*(1-.92f*dim);
        if (won && tv && tv.HasVideo && t>3 && t<5.3f)
        {
            cam.transform.position = screen + new Vector3(.09f,.04f,-1.16f+.11f*(t-3));
            cam.transform.LookAt(screen);
            cam.fieldOfView = 38;
        }
        glow.intensity = 1.6f*pulse;
        if (bulbs) bulbs.SetColor("_EmissionColor",glow.color*(2.5f*pulse));
        if (!won && !switchedOff && (late || t>3))
        {
            switchedOff = true;
            if (tv) tv.SwitchOff();
        }
        song.volume = GameSettings.Music*Ease(t,0,.65f)*(1-Ease(t,duration-1.4f,duration))*(1-dim);
        if (!won) song.pitch = 1-.72f*dim;
        if (crying) crying.volume = .42f*(1-Ease(t,8.6f,10.5f));

        for (int i=0;i<kids.Count;i++)
        {
            var kid = kids[i];
            float angle = 2*Mathf.PI*i/kids.Count + (won ? .29f*t : 0);
            float beat = Mathf.Abs(Mathf.Sin(t*4.4f+i*.3f));
            float height = 1.35f + (i%3)*.055f;
            float scale = height/kid.sprite.bounds.size.y;
            Vector3 feet = new Vector3(7.52f+2.27f*Mathf.Cos(angle),.05f,5.96f+1.08f*Mathf.Sin(angle));
            if (won) feet.y += .16f*beat;
            else
            {
                float offset = i-(kids.Count-1)*.5f;
                feet.x = 7.88f + offset*Mathf.Min(.95f,5.65f/Mathf.Max(1,kids.Count-1))
                    + .022f*dim*Mathf.Sin(t*16+i);
                feet.z = 6.25f - .16f*Mathf.Abs(offset);
            }
            var tr = kid.transform;
            tr.localScale = Vector3.one*scale;
            tr.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(feet-eye,Vector3.up))
                * Quaternion.Euler(0,0,won ? 5*Mathf.Sin(angle+t*4) : 2*dim*Mathf.Sin(t*4+i));
            tr.position = feet + Vector3.up*(height*.5f) - tr.rotation*(kid.sprite.bounds.center*scale);
            kid.color = Color.Lerp(Color.white,new Color(.43f,.48f,.63f),dim);
        }
        if (director)
        {
            if (t>=5.3f) director.sprite = front;
            var pos = Vector3.Lerp(new Vector3(9.95f,.04f,5.4f),
                new Vector3(8.12f,.04f,won ? 4.53f : 3.55f),Ease(t,5.3f,won ? 8.1f : 10.6f));
            if (t>5.3f && t<(won ? 8.1f : 10.6f)) pos.y += .038f*Mathf.Abs(Mathf.Sin(t*7));
            director.transform.position = pos;
            director.transform.forward = Vector3.ProjectOnPlane(pos-eye,Vector3.up).normalized;
            director.color = Color.Lerp(Color.white,new Color(.61f,.63f,.78f),dim);
        }
        foreach (var (paper,p) in scraps)
        {
            float fall = Mathf.Repeat((t-2)*1.14f+p.y,4);
            paper.position = new Vector3(p.x+.24f*Mathf.Sin(t*3+p.z*6),3.9f-fall,p.z);
            paper.rotation = Quaternion.Euler(155*t+p.x*80,97*t,p.y*90+65*t);
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var old = GUI.color;
        float w=Screen.width,h=Screen.height;
        float u=Mathf.Min(w/1280,h/720);
        float fade=Mathf.Max(1-Ease(time,0,.65f),Ease(time,duration-.95f,duration));
        if (!won)
        {
            GUI.color=new Color(.015f,.035f,.11f,late ? .44f : .35f*Ease(time,2,5));
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        }
        GUI.color=Color.black;
        GUI.DrawTexture(new Rect(0,0,w,h*.065f),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h*.935f,w,h*.065f),Texture2D.whiteTexture);
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(27*u)};
        style.normal.textColor=Color.white;
        if (!late && time>7 && time<duration-1.1f)
        {
            GUI.color=new Color(.02f,.025f,.04f,.85f);
            GUI.DrawTexture(new Rect(0,h*.805f,w,h*.13f),Texture2D.whiteTexture);
            GUI.color=new Color(1,.94f,.81f);
            GUI.Label(new Rect(0,h*.805f,w,h*.13f),won ?
                "Ну что, справились! А я в вас и не сомневалась!" : "Я вас об одном просила…",style);
        }
        style.fontSize=Mathf.RoundToInt(15*u);
        GUI.color=Color.white;
        GUI.Label(new Rect(0,h*.935f,w,h*.065f),"ESC   ·   ПРОПУСТИТЬ",style);
        GUI.color=new Color(.018f,.02f,.034f,fade);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        GUI.color=old;
    }

    void OnDestroy()
    {
        if (sun) sun.intensity = sunlight;
        foreach (var m in materials) if (m) Destroy(m);
    }
}

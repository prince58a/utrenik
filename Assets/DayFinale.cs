using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class DayFinale : MonoBehaviour
{
    public static CostumeDay CompletedDay { get; set; }
    static CostumeDay? pending;
    public static void StartMixedDay(){ pending=CostumeDay.Все; SceneManager.LoadScene("Queue"); }
    public static CostumeDay TakeDay(CostumeDay initial)
    {
        var day=pending??initial;
        pending=null;
        return day;
    }
    public static CostumeDay Next(CostumeDay day) => day==CostumeDay.Звери ? CostumeDay.Остальные :
        day==CostumeDay.Остальные ? CostumeDay.Звери : CostumeDay.Все;
    public VideoClip celebration;
    public Texture2D sadScreen;
    public static int Errors { get; private set; }
    public static bool Won { get; private set; }
    public static bool TimedOut { get; private set; }
    public static void SetResult(int errors,int allowed,bool timedOut=false)
    {
        Errors=errors;
        TimedOut=timedOut;
        Won=!timedOut && errors<=allowed;
    }

    VideoPlayer video;
    bool playing;
    Sprite[] kids;
    void Start()
    {
        Camera.main.backgroundColor=Won?new Color(.12f,.29f,.26f):new Color(.12f,.15f,.23f);
        Camera.main.clearFlags=CameraClearFlags.SolidColor;
        if(Won && celebration){
            video=gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake=false;
            video.clip=celebration;
            video.isLooping=false;
            video.renderMode=VideoRenderMode.CameraNearPlane;
            video.targetCamera=Camera.main;
            video.aspectRatio=VideoAspectRatio.FitInside;
            video.audioOutputMode=VideoAudioOutputMode.Direct;
            video.loopPointReached+=p=>EndVideo();
            video.errorReceived+=(p,msg)=>{ Debug.LogWarning(msg); EndVideo(); };
            playing=true;
            video.Play();
        } else if(!Won && !sadScreen){
            kids=new Sprite[3];
            string[] outfits={"Заяц","Тигр","Пират"};
            for(int i=0;i<3;i++) kids[i]=StandIn.Draw(new Child{outfit=outfits[i],shoes=Shoes.Тапочки},true);
        }
    }
    void EndVideo(){ playing=false; video.Stop(); }
    void OnDestroy(){
        if(kids!=null) foreach(var kid in kids){ Destroy(kid.texture); Destroy(kid); }
    }
    void OnGUI()
    {
        float w=Screen.width,h=Screen.height;
        if(playing){
            if(GUI.Button(new Rect(w-130,h-42,120,32),"Пропустить")) EndVideo();
            return;
        }
        if(!Won && sadScreen) GUI.DrawTexture(new Rect(0,0,w,h),sadScreen,ScaleMode.ScaleToFit);
        if(kids!=null){
            float s=Mathf.Min(w*.29f,h*.34f);
            for(int i=0;i<3;i++) GUI.DrawTexture(new Rect(w/2+(i-1.5f)*s,h*.5f-s*.75f,s,s*1.5f),kids[i].texture);
        }
        GUI.Box(new Rect(w/2-145,12,290,58),(Won?"Утренник состоялся!":TimedOut?"Очередь не дождалась":"Утренник отменён")+"\nОшибок за день: "+Errors);
        if(Won && !celebration) GUI.Box(new Rect(w/2-145,h/2-15,290,30),"Здесь будет видео с утренника");
        if(GUI.Button(new Rect(w/2-90,h-54,180,38),Won?"Следующий день":"Повторить день")){
            pending=Won ? Next(CompletedDay) : CompletedDay;
            SceneManager.LoadScene("Queue");
        }
    }
}




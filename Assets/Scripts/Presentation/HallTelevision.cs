using UnityEngine;
using UnityEngine.Video;

public sealed class HallTelevision : MonoBehaviour
{
    [Tooltip("Видео идут по очереди без звука и повторяются по кругу.")]
    public VideoClip[] videos = new VideoClip[2];
    public bool HasVideo => player != null;
    public Vector3 ScreenCenter => transform.Find("TV_Screen").GetComponent<Renderer>().bounds.center;
    VideoPlayer player;
    VideoClip[] playlist;
    RenderTexture picture;
    Material glass;
    Mesh surface;
    int index;
    int failures;
    void Start()
    {
        var screen = transform.Find("TV_Screen").GetComponent<MeshRenderer>();
        glass = screen.material;
        glass.color = new Color(.035f,.046f,.052f);
        playlist = System.Array.FindAll(videos, clip => clip != null);
        if (playlist.Length == 0) return;

        // Project the image across the curved CRT face in viewer coordinates.
        surface = screen.GetComponent<MeshFilter>().mesh;
        var vertices = surface.vertices;
        var uv = new Vector2[vertices.Length];
        var b = screen.bounds;
        for (int i=0;i<vertices.Length;i++)
        {
            Vector3 p = screen.transform.TransformPoint(vertices[i]);
            uv[i] = new Vector2((p.x-b.min.x)/b.size.x,(p.y-b.min.y)/b.size.y);
        }
        surface.uv = uv;
        picture = new RenderTexture(640,480,0);
        picture.Create();
        var previous = RenderTexture.active;
        RenderTexture.active = picture;
        GL.Clear(false,true,Color.black);
        RenderTexture.active = previous;
        glass.EnableKeyword("_EMISSION");
        glass.SetColor("_EmissionColor",Color.white);
        glass.SetTexture("_EmissionMap",picture);
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = picture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.isLooping = playlist.Length == 1;
        if (!player.isLooping) player.loopPointReached += Next;
        player.errorReceived += Failed;
        player.frameReady += FirstFrame;
        Next(player);
    }

    void Next(VideoPlayer source)
    {
        source.clip = playlist[index];
        index = (index+1)%playlist.Length;
        source.sendFrameReadyEvents = true;
        source.Play();
    }

    void FirstFrame(VideoPlayer source,long frame)
    {
        failures = 0;
        source.sendFrameReadyEvents = false;
    }

    void Failed(VideoPlayer source,string message)
    {
        Debug.LogWarning("Телевизор: "+message,this);
        source.Stop();
        if (++failures < playlist.Length) Next(source);
        else SwitchOff();
    }

    public void SwitchOff()
    {
        if (player) player.Stop();
        if (glass) glass.SetColor("_EmissionColor",Color.black);
    }

    void OnDestroy()
    {
        if (player) player.targetTexture = null;
        if (picture) { picture.Release(); Destroy(picture); }
        if (surface) Destroy(surface);
        if (glass) Destroy(glass);
    }
}

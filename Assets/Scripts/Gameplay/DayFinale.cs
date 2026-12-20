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
    public VideoPlayer video;
    public GameObject results;
    public TMPro.TMP_Text score, action;
    public UnityEngine.UI.Button next, skip;
    public UnityEngine.UI.Image background, panel;
    public Sprite winBackground, winPanel, winButton;
    Sprite croppedButton;
    public static int Errors { get; private set; }
    public static bool Won { get; private set; }
    public static bool TimedOut { get; private set; }
    public static void SetResult(int errors,int allowed,bool timedOut=false)
    {
        Errors=errors;
        TimedOut=timedOut;
        Won=!timedOut && errors<=allowed;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (Won)
        {
            background.sprite = winBackground;
            panel.sprite = winPanel;
            score.rectTransform.anchoredPosition = new Vector2(59, -300);
            next.image.rectTransform.anchoredPosition = new Vector2(299, -635);
        }
        var fit = background.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
        fit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;
        fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;

        // Exclude the transparent padding from the clickable area of both button PNGs.
        var button = Won ? winButton : next.image.sprite;
        croppedButton = Sprite.Create(button.texture, new Rect(50, 152, 2072, 414),
            new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        next.image.sprite = croppedButton;
        score.text = (TimedOut ? "Очередь не дождалась  •  " : "") + $"Ошибок за день: {Errors}";
        action.text = Won ? "Следующий день" : "Повторить день";
        next.onClick.AddListener(Continue);
        skip.onClick.AddListener(EndVideo);
        bool playing = Won && video && video.clip;
        results.SetActive(!playing);
        skip.gameObject.SetActive(playing);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(playing ? skip.gameObject : next.gameObject);
        if (!playing) return;
        if (video.audioOutputMode == VideoAudioOutputMode.Direct && video.canSetDirectAudioVolume)
            for (ushort track = 0; track < video.controlledAudioTrackCount; track++)
                video.SetDirectAudioVolume(track, GameSettings.Volume);
        video.loopPointReached += p => EndVideo();
        video.errorReceived += (p, message) => { Debug.LogWarning(message); EndVideo(); };
        video.Play();
    }

    void OnDestroy()
    {
        if (croppedButton) Destroy(croppedButton);
    }

    void EndVideo()
    {
        video.Stop();
        skip.gameObject.SetActive(false);
        results.SetActive(true);
        next.Select();
    }

    void Continue()
    {
        pending = Won ? Next(CompletedDay) : CompletedDay;
        SceneManager.LoadScene("Queue");
    }
}

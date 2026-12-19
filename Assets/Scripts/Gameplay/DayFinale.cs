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
    public GameObject results, sadKids, victory;
    public TMPro.TMP_Text title, score, action;
    public UnityEngine.UI.Button next, skip;
    public UnityEngine.UI.Image sadScreen;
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
        title.text = Won ? "Утренник состоялся!" : TimedOut ? "Очередь не дождалась" : "Утренник отменён";
        score.text = $"Ошибок за день: {Errors}";
        action.text = Won ? "Следующий день" : "Повторить день";
        next.onClick.AddListener(Continue);
        skip.onClick.AddListener(EndVideo);
        sadKids.SetActive(!Won && !sadScreen.sprite);
        sadScreen.gameObject.SetActive(!Won && sadScreen.sprite);
        victory.SetActive(Won);
        bool playing = Won && video && video.clip;
        results.SetActive(!playing);
        skip.gameObject.SetActive(playing);
        if (!playing) return;
        if (video.audioOutputMode == VideoAudioOutputMode.Direct && video.canSetDirectAudioVolume)
            for (ushort track = 0; track < video.controlledAudioTrackCount; track++)
                video.SetDirectAudioVolume(track, GameSettings.Volume);
        video.loopPointReached += p => EndVideo();
        video.errorReceived += (p, message) => { Debug.LogWarning(message); EndVideo(); };
        video.Play();
    }

    void EndVideo()
    {
        video.Stop();
        skip.gameObject.SetActive(false);
        results.SetActive(true);
    }

    void Continue()
    {
        pending = Won ? Next(CompletedDay) : CompletedDay;
        SceneManager.LoadScene("Queue");
    }
}

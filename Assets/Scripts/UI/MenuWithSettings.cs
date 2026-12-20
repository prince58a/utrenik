using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UI = UnityEngine.UI;

public abstract class MenuWithSettings : MonoBehaviour
{
    public GameObject home, settings;
    public UI.Button options;

    [Header("Настройки")]
    public UI.Slider volume, sensitivity;
    public TMP_Text volumeLabel, sensitivityLabel;
    public UI.Toggle invertY;
    public UI.Button reset, back;

    UI.Slider music;
    TMP_Text musicLabel;
    AudioSource soundtrack;

    protected void PlayMusic(string resource)
    {
        soundtrack = gameObject.AddComponent<AudioSource>();
        soundtrack.playOnAwake = false;
        soundtrack.loop = true;
        soundtrack.ignoreListenerPause = true;
        soundtrack.volume = GameSettings.Music;
        soundtrack.clip = Resources.Load<AudioClip>(resource);
        soundtrack.Play();
    }

    // Both settings panels use the same fixed, top-anchored layout.
    void AddMusicRow()
    {
        var panel = settings.transform;
        var caption = panel.Find(volume.name + " — подпись").GetComponent<TMP_Text>();
        var musicCaption = Instantiate(caption, panel);
        musicCaption.name = "Музыка — подпись";
        musicCaption.text = "Музыка";
        musicLabel = Instantiate(volumeLabel, panel);
        musicLabel.name = "Музыка — значение";
        music = Instantiate(volume, panel);
        music.name = "Музыка";

        void Place(Transform item, float top)
        {
            var rect = (RectTransform)item;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
        }
        Place(panel.Find("Заголовок"), 15);
        Place(caption.transform, 100);
        Place(volumeLabel.transform, 100);
        Place(volume.transform, 151);
        Place(musicCaption.transform, 222);
        Place(musicLabel.transform, 222);
        Place(music.transform, 273);
        Place(panel.Find(sensitivity.name + " — подпись"), 344);
        Place(sensitivityLabel.transform, 344);
        Place(sensitivity.transform, 395);
        Place(invertY.transform, 487);
    }

    protected void BindSettings()
    {
        AddMusicRow();
        music.onValueChanged.AddListener(_ => UpdatePreview());
        options.onClick.AddListener(OpenSettings);
        back.onClick.AddListener(CloseSettings);
        reset.onClick.AddListener(() => SetControls(1f, GameSettings.DefaultMusic, 1f, false));
        volume.onValueChanged.AddListener(_ => UpdatePreview());
        sensitivity.onValueChanged.AddListener(_ => UpdatePreview());
        home.SetActive(true);
        settings.SetActive(false);
    }

    void OpenSettings()
    {
        home.SetActive(false);
        settings.SetActive(true);
        SetControls(GameSettings.Volume, GameSettings.Music, GameSettings.MouseSpeed, GameSettings.InvertY);
        EventSystem.current.SetSelectedGameObject(volume.gameObject);
    }

    void SetControls(float sound, float musicLevel, float speed, bool inverted)
    {
        volume.SetValueWithoutNotify(sound * 100);
        music.SetValueWithoutNotify(musicLevel * 100);
        sensitivity.SetValueWithoutNotify(speed * 100);
        invertY.SetIsOnWithoutNotify(inverted);
        UpdatePreview();
    }

    void UpdatePreview()
    {
        AudioListener.volume = volume.value / 100f;
        if (soundtrack) soundtrack.volume = music.value / 100f;
        musicLabel.text = $"{music.value:0}%";
        volumeLabel.text = $"{volume.value:0}%";
        sensitivityLabel.text = $"{sensitivity.value:0}%";
    }

    protected void CloseSettings()
    {
        GameSettings.Save(volume.value / 100f, music.value / 100f, sensitivity.value / 100f, invertY.isOn);
        OnSettingsSaved();
        settings.SetActive(false);
        home.SetActive(true);
        EventSystem.current.SetSelectedGameObject(options.gameObject);
    }

    protected virtual void OnSettingsSaved() { }
}

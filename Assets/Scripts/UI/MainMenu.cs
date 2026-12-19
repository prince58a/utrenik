using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UI = UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [Header("Главное меню")]
    public GameObject home, settings;
    public UI.Button play, options, exit;

    [Header("Настройки")]
    public UI.Slider volume, sensitivity;
    public TMP_Text volumeLabel, sensitivityLabel;
    public UI.Toggle invertY;
    public UI.Button reset, back;

    [Header("Пасхалка")]
    public UI.Button title;
    public GameObject surprise;
    int clicks;

    void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        play.onClick.AddListener(Play);
        options.onClick.AddListener(OpenSettings);
        exit.onClick.AddListener(Quit);
        back.onClick.AddListener(CloseSettings);
        reset.onClick.AddListener(() => SetControls(1f, 1f, false));
        volume.onValueChanged.AddListener(_ => UpdatePreview());
        sensitivity.onValueChanged.AddListener(_ => UpdatePreview());
        if (title && surprise) title.onClick.AddListener(TapTitle);

        home.SetActive(true);
        settings.SetActive(false);
        if (surprise) surprise.SetActive(false);
    }

    void Start() => EventSystem.current.SetSelectedGameObject(play.gameObject);

    void Update()
    {
        if (settings.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
    }

    void OpenSettings()
    {
        home.SetActive(false);
        settings.SetActive(true);
        SetControls(GameSettings.Volume, GameSettings.MouseSpeed, GameSettings.InvertY);
        EventSystem.current.SetSelectedGameObject(volume.gameObject);
    }

    void SetControls(float sound, float speed, bool inverted)
    {
        volume.SetValueWithoutNotify(sound * 100);
        sensitivity.SetValueWithoutNotify(speed * 100);
        invertY.SetIsOnWithoutNotify(inverted);
        UpdatePreview();
    }

    void UpdatePreview()
    {
        AudioListener.volume = volume.value / 100f;
        volumeLabel.text = $"{volume.value:0}%";
        sensitivityLabel.text = $"{sensitivity.value:0}%";
    }

    void CloseSettings()
    {
        GameSettings.Save(volume.value / 100f, sensitivity.value / 100f, invertY.isOn);
        settings.SetActive(false);
        home.SetActive(true);
        EventSystem.current.SetSelectedGameObject(options.gameObject);
    }

    void Play()
    {
        play.interactable = false;
        SceneManager.LoadScene("Queue");
    }

    void TapTitle()
    {
        if (!surprise) return;
        if (surprise.activeSelf || ++clicks == 5)
        {
            surprise.SetActive(!surprise.activeSelf);
            clicks = 0;
        }
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

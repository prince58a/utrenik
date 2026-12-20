using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-500)]
public sealed class PauseMenu : MenuWithSettings
{
    public VisitQueue queue;
    public CanvasGroup gameplayUI;
    public GameObject overlay;
    public Button resume, mainMenu;

    [Header("Как играть")]
    public bool showGuideOnStart = true;
    public Button help;
    public GameGuide guide;

    float previousTimeScale;
    bool previousAudioPause;

    void Awake()
    {
        BindSettings();
        resume.onClick.AddListener(Resume);
        mainMenu.onClick.AddListener(ReturnToMenu);
        help.interactable = guide.pages.Length > 0;
        help.onClick.AddListener(() => OpenGuide(false));
        guide.gameObject.SetActive(false);
        overlay.SetActive(false);
    }

    void OpenGuide(bool introduction)
    {
        home.SetActive(false);
        guide.Open(introduction, FinishGuide);
    }

    void FinishGuide()
    {
        guide.gameObject.SetActive(false);
        home.SetActive(true);
        if (guide.IsIntroduction) Resume();
        else EventSystem.current.SetSelectedGameObject(help.gameObject);
    }

    // The opening sequence disables the Canvas during Start.
    // Wait until the HUD is active before pausing the queue for the guide.
    bool firstFrame = true;

    void Update()
    {
        if (firstFrame)
        {
            firstFrame = false;
            PlayMusic("QueueMusic");
            if (showGuideOnStart && guide.pages.Length > 0)
            {
                Pause();
                OpenGuide(true);
                return;
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape)) HandleEscape();
    }

    void HandleEscape()
    {
        if (!queue.Paused) Pause();
        else if (guide.gameObject.activeSelf)
        {
            if (!guide.IsIntroduction) FinishGuide();
        }
        else if (settings.activeSelf) CloseSettings();
        else Resume();
    }

    void Pause()
    {
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        queue.Paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        queue.player.SetPaused(true);
        // The pause overlay has its own CanvasGroup that ignores this parent.
        gameplayUI.interactable = gameplayUI.blocksRaycasts = false;
        overlay.SetActive(true);
        EventSystem.current.SetSelectedGameObject(resume.gameObject);
    }

    protected override void OnSettingsSaved() => queue.player.ApplySettings();

    void RestoreTime()
    {
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        queue.Paused = false;
        gameplayUI.interactable = gameplayUI.blocksRaycasts = true;
    }

    void Resume()
    {
        EventSystem.current.SetSelectedGameObject(null);
        overlay.SetActive(false);
        RestoreTime();
        queue.player.SetPaused(false);
    }

    void ReturnToMenu()
    {
        RestoreTime();
        SceneManager.LoadScene("MainMenu");
    }

    void OnDisable()
    {
        if (queue && queue.Paused) RestoreTime();
    }
}

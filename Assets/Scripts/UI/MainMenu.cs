using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UI = UnityEngine.UI;

public sealed class MainMenu : MenuWithSettings
{
    [Header("Главное меню")]
    public UI.Button play, exit;

    [Header("Пасхалка")]
    public UI.Button title;
    public GameObject surprise;
    int clicks;

    void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        play.onClick.AddListener(Play);
        BindSettings();
        exit.onClick.AddListener(Quit);
        if (title && surprise) title.onClick.AddListener(TapTitle);
        if (surprise) surprise.SetActive(false);
    }

    void Start()
    {
        PlayMusic("MenuMusic");
        EventSystem.current.SetSelectedGameObject(play.gameObject);
    }

    void Update()
    {
        if (settings.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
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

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

    protected void BindSettings()
    {
        options.onClick.AddListener(OpenSettings);
        back.onClick.AddListener(CloseSettings);
        reset.onClick.AddListener(() => SetControls(1f, 1f, false));
        volume.onValueChanged.AddListener(_ => UpdatePreview());
        sensitivity.onValueChanged.AddListener(_ => UpdatePreview());
        home.SetActive(true);
        settings.SetActive(false);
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

    protected void CloseSettings()
    {
        GameSettings.Save(volume.value / 100f, sensitivity.value / 100f, invertY.isOn);
        OnSettingsSaved();
        settings.SetActive(false);
        home.SetActive(true);
        EventSystem.current.SetSelectedGameObject(options.gameObject);
    }

    protected virtual void OnSettingsSaved() { }
}

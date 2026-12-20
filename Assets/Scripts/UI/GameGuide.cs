using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GameGuide : MonoBehaviour
{
    [Serializable]
    public class Page
    {
        [Tooltip("Назначьте готовую картинку в Source Image. Текстовая панель скроется автоматически.")]
        public Image artwork;
        public GameObject placeholder;
    }

    public Page[] pages;
    public Button previous, next;
    public TMP_Text counter, nextLabel;
    public GameObject escapeHint;

    public bool IsIntroduction { get; private set; }
    int index;
    Action finished;

    void Awake()
    {
        previous.onClick.AddListener(() => ShowPage(index - 1));
        next.onClick.AddListener(Advance);
    }

    public void Open(bool introduction, Action onFinished)
    {
        IsIntroduction = introduction;
        finished = onFinished;
        gameObject.SetActive(true);
        ShowPage(0);
    }

    void ShowPage(int pageIndex)
    {
        index = Mathf.Clamp(pageIndex, 0, pages.Length - 1);
        for (int i = 0; i < pages.Length; i++)
        {
            var page = pages[i];
            page.artwork.gameObject.SetActive(i == index);
            if (page.placeholder) page.placeholder.SetActive(!page.artwork.sprite);
        }
        counter.text = $"{index + 1} / {pages.Length}";
        previous.interactable = index > 0;
        bool last = index == pages.Length - 1;
        escapeHint.SetActive(!IsIntroduction && !last);
        nextLabel.text = last ? (IsIntroduction ? "Начать" : "К паузе") : "Вперёд";
        if (index == 0) EventSystem.current.SetSelectedGameObject(next.gameObject);
    }

    void Advance()
    {
        if (index + 1 < pages.Length) ShowPage(index + 1);
        else finished();
    }
}

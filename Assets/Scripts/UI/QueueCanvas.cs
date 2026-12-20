using System;
using TMPro;
using UnityEngine;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

public sealed class QueueCanvas : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public Button button;
        public TMP_Text label;
        public GameObject indicator;
    }

    [Serializable]
    public class Pocket
    {
        public UnityEngine.UI.RawImage icon;
        public TMP_Text caption;

        public void Show(PocketItem[] items, PocketIcons icons)
        {
            icon.texture = items.Length > 0 ? icons.Get(items[0]) : null;
            icon.enabled = icon.texture;
            caption.text = items.Length == 0 ? "Пусто" : string.Join(", ", items).Replace("ИгрушечнаяСабля", "Игрушечная сабля");
        }
    }

    public VisitQueue queue;
    [Header("Рабочее место")]
    public GameObject desk, waiting, card, emptyDay, controls;
    public TMP_Text theme, status, nameLabel, document, appearance, returnRule, hint;
    public Button mixedDay, focus;
    public TMP_Text controlsText;
    [Header("Журнал")]
    public GameObject journal, details, pageBar;
    public Button open, close, prev, next;
    public TMP_Text record, pageNumber, count;
    public Row[] entries, checks;
    [Header("Осмотр")]
    public Button shoes, pockets, ask, back;
    public GameObject pocketPanel;
    public Pocket left, right;
    public TMP_Text answer;
    public Button admit, repair, reject;
    [Header("Время")]
    public GameObject timer;
    public TMP_Text remaining, debt;
    public Image timeBar, fade;

    DeskPlayer Player => queue.player;
    ChildRecord selected;
    int page, lastVisit = -1, lastSecond = int.MinValue, lastDebt = -1;
    bool journalOpen = true, heard;
    VisitQueue.Phase? lastPhase;
    DeskPlayer.Detail lastDetail;
    bool lastAtDesk, lastPaused;
    string deskKeys, lookKeys, seatKeys;

    void Awake()
    {
        // The editor preview stays hidden until the first unpaused refresh.
        desk.SetActive(false);
        controls.SetActive(false);
        timer.SetActive(false);
        string key = Player.useSeat.ToString();
        deskKeys = $"ПКМ   Осмотреться      ·      {key}   Встать      ·      Esc   Пауза";
        lookKeys = $"ПКМ   Обзор      ·      Пробел   К столу      ·      {key}   Встать      ·      Esc   Пауза";
        seatKeys = $"WASD   Движение      ·      {key}   Сесть      ·      Esc   Пауза";
        open.onClick.AddListener(() => SetJournal(true));
        close.onClick.AddListener(() => SetJournal(false));
        prev.onClick.AddListener(() => ChangePage(-1));
        next.onClick.AddListener(() => ChangePage(1));
        for (int i = 0; i < entries.Length; i++)
        {
            int row = i;
            entries[i].button.onClick.AddListener(() => SelectRecord(row));
        }
        for (int i = 0; i < checks.Length; i++)
        {
            int index = i;
            checks[i].button.onClick.AddListener(() => Mark(index));
        }
        shoes.onClick.AddListener(() => Inspect(DeskPlayer.Detail.Shoes));
        pockets.onClick.AddListener(() => Inspect(DeskPlayer.Detail.Pockets));
        back.onClick.AddListener(() => Player.Focus());
        focus.onClick.AddListener(() => Player.Focus());
        ask.onClick.AddListener(() => { heard = true; Refresh(); });
        admit.onClick.AddListener(() => queue.Decide(Admission.Decision.Admit));
        repair.onClick.AddListener(() => queue.Decide(Admission.Decision.Return));
        reject.onClick.AddListener(() => queue.Decide(Admission.Decision.Reject));
        mixedDay.onClick.AddListener(DayFinale.StartMixedDay);
    }

    void Inspect(DeskPlayer.Detail detail)
    {
        Player.Focus(Player.Inspection == detail ? DeskPlayer.Detail.None : detail);
    }

    void SetJournal(bool visible)
    {
        journalOpen = visible;
        Refresh();
    }

    void ChangePage(int delta)
    {
        page = Mathf.Clamp(page + delta, 0, (queue.DailyJournal.Count - 1) / entries.Length);
        selected = null;
        Refresh();
    }

    void SelectRecord(int row)
    {
        var entry = queue.DailyJournal[page * entries.Length + row];
        selected = selected == entry ? null : entry;
        Refresh();
    }

    void Mark(int index)
    {
        if (selected == null || selected != queue.CurrentRecord) return;
        var sheet = queue.ChecksFor(selected);
        sheet.Set(index, !sheet.IsMarked(index));
        checks[index].indicator.SetActive(sheet.IsMarked(index));
    }

    void RefreshJournal()
    {
        open.gameObject.SetActive(!journalOpen);
        journal.SetActive(journalOpen);
        if (!journalOpen) return;
        var list = queue.DailyJournal;
        count.text = list.Count.ToString("00");
        int pages = (list.Count + entries.Length - 1) / entries.Length;
        pageBar.SetActive(pages > 1);
        pageNumber.text = $"{page + 1} / {pages}";
        prev.interactable = page > 0;
        next.interactable = page + 1 < pages;
        for (int i = 0; i < entries.Length; i++)
        {
            int index = page * entries.Length + i;
            var row = entries[i];
            row.button.gameObject.SetActive(index < list.Count);
            if (index >= list.Count) continue;
            var entry = list[index];
            row.label.text = $"{entry.surname} {entry.firstName}   ·   {entry.group}";
            row.indicator.SetActive(entry == selected);
        }
        details.SetActive(selected != null);
        if (selected == null) return;
        record.text = selected.Summary;
        var sheet = queue.ChecksFor(selected);
        bool editable = selected == queue.CurrentRecord;
        for (int i = 0; i < checks.Length; i++)
        {
            var row = checks[i];
            row.button.gameObject.SetActive(i < sheet.Count);
            if (i >= sheet.Count) continue;
            row.label.text = sheet.Label(i);
            row.button.interactable = editable;
            row.indicator.SetActive(sheet.IsMarked(i));
        }
    }

    void Refresh()
    {
        if (queue.Day == null) return;
        bool empty = queue.DailyJournal.Count == 0;
        emptyDay.SetActive(empty);
        desk.SetActive(Player.AtDesk && !empty && !queue.Transitioning);
        if (!desk.activeSelf) return;

        theme.text = queue.ThemeLabel;
        RefreshJournal();
        var child = queue.CurrentChild;
        waiting.SetActive(child == null);
        card.SetActive(child != null);
        status.text = queue.State == VisitQueue.Phase.Approaching ? "Ребёнок подходит" :
            queue.State == VisitQueue.Phase.Leaving ? "Ребёнок уходит" : "Очередь закончилась";
        back.gameObject.SetActive(child != null && Player.Inspection != DeskPlayer.Detail.None);
        pocketPanel.SetActive(child != null && Player.Inspection == DeskPlayer.Detail.Pockets);
        if (child == null) return;
        var c = child.card;
        nameLabel.text = $"{c.firstName} {c.surname}";
        document.text = $"{c.age} лет  ·  {c.group}\nФото: {c.portrait}\nКостюм: {c.costume}\nСтих: «{c.poem}»";
        appearance.text = $"{child.appearance}  ·  {child.outfit}\n{child.parts}";
        returnRule.text = "Исправление костюма: " + string.Join(", ", queue.returnGroups);
        ask.gameObject.SetActive(!heard);
        answer.gameObject.SetActive(heard);
        answer.text = $"{c.firstName}: «{child.spokenTitle}»";
        hint.text = "Выберите решение";
        admit.interactable = repair.interactable = reject.interactable = queue.CanDecide;
        if (pocketPanel.activeSelf)
        {
            left.Show(child.left, queue.icons);
            right.Show(child.right, queue.icons);
        }
    }

    void LateUpdate()
    {
        if (!queue || queue.Paused || queue.Day == null) return;
        fade.gameObject.SetActive(queue.Transitioning);
        if (queue.Transitioning) fade.canvasRenderer.SetAlpha(queue.Fade);
        bool visible = !queue.InHall && !queue.Transitioning && !queue.Clock.Lost;
        controls.SetActive(visible);
        timer.SetActive(visible && queue.CurrentChild != null);
        if (!visible)
        {
            desk.SetActive(false);
            emptyDay.SetActive(false);
            return;
        }
        if (lastVisit != queue.Index)
        {
            selected = null;
            heard = false;
        }
        if (lastVisit != queue.Index || lastPhase != queue.State || lastAtDesk != Player.AtDesk ||
            lastDetail != Player.Inspection)
        {
            lastVisit = queue.Index;
            lastPhase = queue.State;
            lastAtDesk = Player.AtDesk;
            lastDetail = Player.Inspection;
            Refresh();
        }

        focus.gameObject.SetActive(Player.Looking && !Player.Captured);
        controlsText.text = Player.AtDesk ? deskKeys :
            Player.Seated ? lookKeys :
            !Player.Captured ? "ЛКМ   Вернуться к управлению    ·    Esc   Пауза" :
            Player.NearSeat ? seatKeys : "WASD   Ходьба    ·    Shift   Бег    ·    Пробел   Прыжок    ·    Esc   Пауза";
        if (!timer.activeSelf) return;
        int seconds = (int)Math.Ceiling(queue.Clock.Remaining);
        int tenths = Mathf.RoundToInt((float)queue.Clock.Debt * 10);
        if (seconds != lastSecond) remaining.text = $"{seconds} с";
        bool paused = queue.InspectionPaused;
        if (tenths != lastDebt || paused != lastPaused)
            debt.text = paused ? $"Пауза  ·  долг {tenths / 10f:0.0} с" : $"Долг  {tenths / 10f:0.0} / {InspectionClock.Limit} с";
        lastPaused = paused;
        lastSecond = seconds;
        lastDebt = tenths;
        timeBar.fillAmount = Mathf.Clamp01((float)(queue.Clock.Remaining / InspectionClock.Budget));
    }
}

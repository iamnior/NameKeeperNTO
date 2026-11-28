using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class JournalUI : MonoBehaviour
{
    [Header("Кнопки (только мышь)")]
    [SerializeField] private Button journalButton;
    [SerializeField] private GameObject unreadDot;

    [Header("Панель")]
    [SerializeField] private RectTransform journalPanel;
    [SerializeField] private CanvasGroup dimBackground;


    [Header("Вкладки")]
    [SerializeField] private Button tutorialTabButton;
    [SerializeField] private Button passengersTabButton;
    [SerializeField] private Button announcementsTabButton;
    [Tooltip("Неактивная закладка")]
    [SerializeField] private Sprite bookmarkIdle;
    [Tooltip("Активная (выбранная) закладка")]
    [SerializeField] private Sprite bookmarkActive;
    [SerializeField] private GameObject tutorialPage;
    [SerializeField] private GameObject passengersPage;
    [SerializeField] private GameObject announcementsPage;
    [SerializeField] private TMP_Text tutorialText;

    [Header("Жильцы")]
    [SerializeField] private Transform passengerListContent;
    [SerializeField] private GameObject passengerButtonPrefab;
    [SerializeField] private TMP_Text dossierText;
    [SerializeField] private Transform notesContent;
    [SerializeField] private ScrollRect notesScrollRect;
    [SerializeField] private GameObject shiftHeaderPrefab;
    [SerializeField] private GameObject notePrefab;

    [Header("Объявления")]
    [SerializeField] private Transform announcementsContent;
    [SerializeField] private GameObject announcementPrefab;

    [Header("Данные для досье")]
    [SerializeField] private List<PassengerCard> allPassengers = new List<PassengerCard>();

    private bool isOpen;
    private bool tutorialShownOnce;
    private int currentPage;
    private string selectedPassenger;

    private void Awake()
    {
        journalPanel.gameObject.SetActive(false);
        dimBackground.alpha = 0f;
        dimBackground.gameObject.SetActive(false);
        if (tutorialText != null) tutorialText.text = JournalTutorial.Text;
        SetupNotesLayout();
    }

    private void SetupNotesLayout()
    {
        if (notesContent == null) return;
        var contentRt = notesContent as RectTransform;
        if (contentRt != null)
        {
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = new Vector2(contentRt.anchoredPosition.x, 0f);
        }
        var vlg = notesContent.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = notesContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(0, 0, 4, 12);
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var fitter = notesContent.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = notesContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        SetupNotesScroll();
    }

    private void SetupNotesScroll()
    {
        if (notesContent == null) return;
        if (notesScrollRect == null) notesScrollRect = notesContent.GetComponentInParent<ScrollRect>();
        if (notesScrollRect == null)
        {
            var viewport = notesContent.parent as RectTransform;
            if (viewport == null) { Debug.LogError("JournalUI: notesContent должен лежать внутри RectTransform-вьюпорта страницы журнала"); return; }
            if (viewport.GetComponent<RectMask2D>() == null && viewport.GetComponent<Mask>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            notesScrollRect = viewport.gameObject.GetComponent<ScrollRect>();
            if (notesScrollRect == null) notesScrollRect = viewport.gameObject.AddComponent<ScrollRect>();
            notesScrollRect.viewport = viewport;
            Debug.Log("JournalUI: ScrollRect для заметок создан кодом на " + viewport.name + " — слайдер в сцене не нужен");
        }
        notesScrollRect.content = notesContent as RectTransform;
        notesScrollRect.horizontal = false;
        notesScrollRect.vertical = true;
        notesScrollRect.movementType = ScrollRect.MovementType.Clamped;
        notesScrollRect.inertia = true;
        notesScrollRect.decelerationRate = 0.135f;
        notesScrollRect.scrollSensitivity = 30f;
        notesScrollRect.verticalScrollbar = null;
        notesScrollRect.horizontalScrollbar = null;
        notesScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        if (notesScrollRect.viewport != null && notesScrollRect.viewport.GetComponent<RectMask2D>() == null && notesScrollRect.viewport.GetComponent<Mask>() == null) notesScrollRect.viewport.gameObject.AddComponent<RectMask2D>();
    }

    private static void SetupNoteText(GameObject go)
    {
        var tmp = go.GetComponentInChildren<TMP_Text>();
        if (tmp == null) return;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        var tmpRt = tmp.rectTransform;
        tmpRt.anchorMin = new Vector2(0f, 0f);
        tmpRt.anchorMax = new Vector2(1f, 1f);
        tmpRt.offsetMin = Vector2.zero;
        tmpRt.offsetMax = Vector2.zero;
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        Canvas.ForceUpdateCanvases();
        tmp.ForceMeshUpdate();
        float h = tmp.preferredHeight;
        if (h <= 0f) h = 24f;
        le.preferredHeight = h;
        le.minHeight = h;
        le.flexibleHeight = 0f;
        var rt = go.transform as RectTransform;
        if (rt != null) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
    }

    private void OnEnable()
    {
        journalButton.onClick.AddListener(Toggle);
        tutorialTabButton.onClick.AddListener(() => SwitchPage(0));
        passengersTabButton.onClick.AddListener(() => SwitchPage(1));
        announcementsTabButton.onClick.AddListener(() => SwitchPage(2));
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.OnEntryAdded += HandleEntryAdded;
            JournalManager.Instance.OnAnnouncementAdded += HandleAnnouncementAdded;
            JournalManager.Instance.OnUnreadChanged += RefreshDot;
        }
    }

    private void OnDisable()
    {
        journalButton.onClick.RemoveListener(Toggle);
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.OnEntryAdded -= HandleEntryAdded;
            JournalManager.Instance.OnAnnouncementAdded -= HandleAnnouncementAdded;
            JournalManager.Instance.OnUnreadChanged -= RefreshDot;
        }
    }

    private void Toggle() { if (isOpen) Close(); else Open(); }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        dimBackground.gameObject.SetActive(true);
        dimBackground.alpha = 0.6f;
        journalPanel.gameObject.SetActive(true);

        SwitchPageInstant(tutorialShownOnce ? 1 : 0);
        tutorialShownOnce = true;

        JournalManager.Instance?.MarkAllViewed();
        RefreshDot();

        Canvas.ForceUpdateCanvases();
        if (passengersPage != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(passengersPage.GetComponent<RectTransform>());
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        journalPanel.gameObject.SetActive(false);
        dimBackground.alpha = 0f;
        dimBackground.gameObject.SetActive(false);
    }

    public void SetJournalIconVisible(bool visible)
    {
        if (isOpen && !visible) return;
        if (journalButton != null) journalButton.gameObject.SetActive(visible);
        if (unreadDot != null) unreadDot.SetActive(visible && JournalManager.Instance != null && JournalManager.Instance.HasUnread && !isOpen);
    }

    private void SwitchPageInstant(int page)
    {
        currentPage = page;
        tutorialPage.SetActive(page == 0);
        passengersPage.SetActive(page == 1);
        announcementsPage.SetActive(page == 2);
        UpdateTabSprites(page);
        if (page == 1) RebuildPassengers();
        if (page == 2) RebuildAnnouncements();
    }

    private void UpdateTabSprites(int page)
    {
        if (bookmarkIdle == null || bookmarkActive == null) return;
        SetTabSprite(tutorialTabButton, page == 0);
        SetTabSprite(passengersTabButton, page == 1);
        SetTabSprite(announcementsTabButton, page == 2);
    }

    private void SetTabSprite(Button tab, bool isActive)
    {
        if (tab == null) return;
        var img = tab.GetComponent<Image>();
        if (img != null) img.sprite = isActive ? bookmarkActive : bookmarkIdle;
    }

    private void SwitchPage(int page)
    {
        SwitchPageInstant(page);
    }

    private void RebuildPassengers()
    {
        ClearChildren(passengerListContent);
        foreach (var card in allPassengers)
        {
            var go = Instantiate(passengerButtonPrefab, passengerListContent);
            go.GetComponentInChildren<TMP_Text>().text = card.passengerName;
            string name = card.passengerName;
            var btn = go.GetComponent<Button>(); if (btn == null) btn = go.GetComponentInChildren<Button>();
            if (btn != null) btn.onClick.AddListener(() => SelectPassenger(name));
            else Debug.LogError("PassengerButtonPrefab: нет компонента Button ни на корне, ни в детях — добавь Button на корневой объект префаба");
        }
        if (selectedPassenger == null && allPassengers.Count > 0) SelectPassenger(allPassengers[0].passengerName);
        else if (selectedPassenger != null) SelectPassenger(selectedPassenger);
    }

    private void SelectPassenger(string passengerName)
    {
        selectedPassenger = passengerName;
        var card = allPassengers.Find(p => p.passengerName == passengerName);
        if (card == null) return;
        dossierText.text = card.passengerName + ", " + card.age + " лет, " + card.floor + " этаж, кв. " + card.apartment + "\n" + card.dossierText;
        Canvas.ForceUpdateCanvases();
        var rightPage = dossierText.rectTransform.parent as RectTransform;
        if (rightPage != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rightPage);
        ClearChildren(notesContent);
        var grouped = JournalManager.Instance.State.GetEntriesGroupedByShift(passengerName);
        var shifts = new List<int>(grouped.Keys); shifts.Sort();
        foreach (int shift in shifts)
        {
            var header = Instantiate(shiftHeaderPrefab, notesContent);
            var headerTmp = header.GetComponentInChildren<TMP_Text>();
            if (headerTmp != null) headerTmp.text = "Смена " + shift + ":";
            SetupNoteText(header);
            foreach (var e in grouped[shift])
            {
                var note = Instantiate(notePrefab, notesContent);
                var noteTmp = note.GetComponentInChildren<TMP_Text>();
                if (noteTmp != null) noteTmp.text = "[" + e.zoneName + "] " + e.text;
                SetupNoteText(note);
            }
        }
        Canvas.ForceUpdateCanvases();
        if (notesContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(notesContent as RectTransform);
        if (notesScrollRect != null) notesScrollRect.verticalNormalizedPosition = 1f;
   }


    private void RebuildAnnouncements()
    {
        ClearChildren(announcementsContent);
        foreach (var a in JournalManager.Instance.State.announcements)
        {
            var go = Instantiate(announcementPrefab, announcementsContent);
            go.GetComponentInChildren<TMP_Text>().text = "Смена " + a.shiftNumber + ": " + a.title + "\n" + a.text;
            JournalManager.Instance.MarkAnnouncementRead(a);
        }
    }

    private void HandleEntryAdded(JournalEntry entry)
    {
        RefreshDot();
        if (!isOpen) return;
        if (currentPage == 1 && entry.passengerName == selectedPassenger)
        {
            SelectPassenger(selectedPassenger);
        }
    }

    private void HandleAnnouncementAdded(AnnouncementEntry entry) { RefreshDot(); }

    private void RefreshDot()
    {
        bool show = JournalManager.Instance != null && JournalManager.Instance.HasUnread && !isOpen;
        if (unreadDot == null) return;
        unreadDot.SetActive(show);
    }

    private void ClearChildren(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }
}
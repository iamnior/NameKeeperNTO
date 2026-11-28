using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InspectionManager : MonoBehaviour
{
    [Header("Зоны осмотра (порядок: Face, Hands, Shoes, Clothes, Items, Mirror)")]
    public List<Button> zoneButtons = new List<Button>();
    [Tooltip("Родитель кнопок зон (ZoneContainer). Если он выключен в сцене, клики не дойдут до кнопок, даже если сами кнопки активны.")]
    public GameObject zoneContainer;
    [Header("Диалог — VN-плашка внизу экрана")]
    [Tooltip("Постоянная нижняя плашка с текстом: внутри неё только AnswerText")]
    public GameObject dialoguePanel;
    public CanvasGroup dialogueGroup;
    public TMP_Text answerText;
    [Tooltip("Кнопка на самой VN-плашке: клик закрывает диалог досрочно")]
    public Button dialogueCloseButton;
    [Tooltip("Полноэкранный прозрачный блокер под плашкой: пока диалог виден, сцена не кликается, клик по нему тоже закрывает диалог")]
    public GameObject dialogueBlocker;
    private Coroutine dialogueFadeRoutine;
    private bool dialogueVisible;
    [Header("Полоска Вопросы — как титул смены, полупрозрачная")]
    [Tooltip("Кнопка-полоска целиком. Показывается только когда есть вопросы, появляется плавно.")]
    public Button dialogueToggleButton;
    public CanvasGroup dialogueStripGroup;
    public TMP_Text dialogueToggleText;
    [Header("Выезжающие вопросы")]
    public GameObject optionsContainer;
    public CanvasGroup optionsGroup;
    public RectTransform optionsRect;
    [Tooltip("Вопросы-плашки. Каждая кнопка — отдельный вопрос, клик сразу показывает ответ в VN-плашке. Контейнер растёт снизу вверх.")]
    public List<Button> optionButtons = new List<Button>();
    private bool optionsOpen;
    private bool stripVisible;
    private Coroutine stripRoutine;
    private Coroutine optionsRoutine;
    private Vector2 optionsShownPos;
    private Vector2 optionsHiddenPos;
    private bool optionsPosReady;
    [Header("Связи")]
    public ShiftUI shiftUI;
    public JournalUI journalUI;
    [Tooltip("Сколько секунд держать VN-плашку после последней фразы, потом скрыть")]
    public float dialogueHideDelay = 4f;
    private Coroutine dialogueHideRoutine;

    public int FoundTruth { get; private set; }
    private PassengerCard card;
    private PassengerModel model;
    private HashSet<ClueData> inspectedClues = new HashSet<ClueData>();
    private List<DialogueOption> availableQuestions = new List<DialogueOption>();
    private bool active;

    private void Awake()
    {
        Debug.Log("InspectionManager.Awake: кнопок зон назначено: " + zoneButtons.Count);
        for (int i = 0; i < zoneButtons.Count; i++)
        {
            int idx = i;
            var zb = zoneButtons[i];
            if (zb == null) { Debug.LogError("InspectionManager: Zone Buttons[" + idx + "] (" + (InspectionZone)idx + ") не назначена в Inspector"); continue; }
            // Без Image у Button нет Raycast Target — клик не попадает в зону вообще и OnZoneClicked не вызывается.
            var zimg = zb.GetComponent<Image>();
            if (zimg == null) { zimg = zb.gameObject.AddComponent<Image>(); Debug.LogWarning("InspectionManager: у зоны " + (InspectionZone)idx + " не было Image, добавил автоматически"); }
            zimg.color = new Color(1f, 0.937f, 0.769f, 0.07f);
            zimg.raycastTarget = true;
            if (zb.GetComponent<ZoneHover>() == null) zb.gameObject.AddComponent<ZoneHover>();
            zb.onClick.AddListener(() => OnZoneClicked((InspectionZone)idx));
        }
        if (zoneContainer == null && zoneButtons.Count > 0 && zoneButtons[0] != null && zoneButtons[0].transform.parent != null) { zoneContainer = zoneButtons[0].transform.parent.gameObject; Debug.Log("InspectionManager.Awake: ZoneContainer не назначен, взял родителя первой зоны: " + zoneContainer.name); }
        if (optionsRect != null) { optionsRect.pivot = new Vector2(0.5f, 0f); optionsShownPos = optionsRect.anchoredPosition; optionsHiddenPos = optionsShownPos + new Vector2(0f, -30f); optionsPosReady = true; }
        if (optionsContainer != null) optionsContainer.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (dialogueGroup != null) dialogueGroup.alpha = 0f;
        dialogueVisible = false;
        if (dialogueBlocker != null) { dialogueBlocker.SetActive(false); var bb = dialogueBlocker.GetComponent<Button>(); if (bb != null) { bb.onClick.RemoveAllListeners(); bb.onClick.AddListener(CloseDialogue); } }
        if (dialogueCloseButton != null) { dialogueCloseButton.onClick.RemoveAllListeners(); dialogueCloseButton.onClick.AddListener(CloseDialogue); }
        SetStripInstant(false);
    }
    private void SetStripInstant(bool show)
    {
        stripVisible = show;
        if (dialogueStripGroup != null) { dialogueStripGroup.alpha = show ? 1f : 0f; dialogueStripGroup.interactable = show; dialogueStripGroup.blocksRaycasts = show; }
        if (dialogueToggleButton != null) dialogueToggleButton.gameObject.SetActive(show);
    }
    private void RefreshStrip()
    {
        bool shouldShow = active && availableQuestions.Count > 0;
        if (shouldShow == stripVisible) return;
        if (stripRoutine != null) StopCoroutine(stripRoutine);
        stripRoutine = StartCoroutine(FadeStrip(shouldShow));
    }
    private IEnumerator FadeStrip(bool show)
    {
        stripVisible = show;
        if (show && dialogueToggleButton != null) dialogueToggleButton.gameObject.SetActive(true);
        if (dialogueStripGroup == null) { SetStripInstant(show); yield break; }
        float from = dialogueStripGroup.alpha; float to = show ? 1f : 0f; float t = 0f;
        dialogueStripGroup.interactable = false; dialogueStripGroup.blocksRaycasts = false;
        while (t < 0.4f) { t += Time.deltaTime; dialogueStripGroup.alpha = Mathf.Lerp(from, to, t / 0.4f); yield return null; }
        dialogueStripGroup.alpha = to;
        dialogueStripGroup.interactable = show; dialogueStripGroup.blocksRaycasts = show;
        if (!show && dialogueToggleButton != null) dialogueToggleButton.gameObject.SetActive(false);
    }
    private IEnumerator SlideOptions(bool open)
    {
        if (optionsContainer == null) yield break;
        if (open) { optionsContainer.SetActive(true); RefreshOptions(); }
        float dur = 0.35f; float t = 0f;
        Vector2 fromPos = optionsRect != null ? optionsRect.anchoredPosition : Vector2.zero;
        Vector2 toPos = open ? optionsShownPos : optionsHiddenPos;
        float fromA = optionsGroup != null ? optionsGroup.alpha : 1f; float toA = open ? 1f : 0f;
        while (t < dur) { t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, t / dur); if (optionsRect != null && optionsPosReady) optionsRect.anchoredPosition = Vector2.Lerp(fromPos, toPos, k); if (optionsGroup != null) optionsGroup.alpha = Mathf.Lerp(fromA, toA, k); yield return null; }
        if (optionsRect != null && optionsPosReady) optionsRect.anchoredPosition = toPos;
        if (optionsGroup != null) optionsGroup.alpha = toA;
        if (!open) optionsContainer.SetActive(false);
    }
    public void BeginTrip(PassengerCard c, PassengerModel m)
    {
        card = c; model = m; FoundTruth = 0; active = true; inspectedClues.Clear(); availableQuestions.Clear(); optionsOpen = false;
        Debug.Log("InspectionManager.BeginTrip: " + c.passengerName + ", fake=" + (m == c.fakeModel) + ", улик в модели: " + (m.clues == null ? -1 : m.clues.Count) + (m.clues != null ? " [" + string.Join(", ", m.clues.ConvertAll(x => x.zone + ":" + x.zoneName)) + "]" : ""));
        foreach (var q in model.baseQuestions) foreach (var o in q.options) availableQuestions.Add(o);
        ApplyZoneLayout();
        if (optionsContainer != null) optionsContainer.SetActive(false);
        SetStripInstant(false);
        if (dialogueToggleButton != null) { dialogueToggleButton.onClick.RemoveAllListeners(); dialogueToggleButton.onClick.AddListener(ToggleOptions); }
        if (dialogueToggleText != null) dialogueToggleText.text = "▲ Вопросы";
        RefreshOptions();
        RefreshStrip();
        if (!string.IsNullOrEmpty(model.greeting)) ShowDialogueText(model.greeting);
        else HideDialoguePanel();
        shiftUI.SetGreeting("");
    }
    public void EndTrip() { active = false; optionsOpen = false; if (stripRoutine != null) StopCoroutine(stripRoutine); if (optionsRoutine != null) StopCoroutine(optionsRoutine); if (dialogueHideRoutine != null) { StopCoroutine(dialogueHideRoutine); dialogueHideRoutine = null; } if (dialogueFadeRoutine != null) { StopCoroutine(dialogueFadeRoutine); dialogueFadeRoutine = null; } dialogueVisible = false; if (dialoguePanel != null) dialoguePanel.SetActive(false); if (dialogueGroup != null) dialogueGroup.alpha = 0f; SetSceneBlocked(false); SetZones(false); if (optionsContainer != null) optionsContainer.SetActive(false); SetStripInstant(false); SetJournalVisible(true); }
    private void ToggleOptions() { if (!active || !stripVisible || dialogueVisible) return; optionsOpen = !optionsOpen; if (dialogueToggleText != null) dialogueToggleText.text = optionsOpen ? "▼ Вопросы" : "▲ Вопросы"; if (optionsRoutine != null) StopCoroutine(optionsRoutine); if (optionsRect != null && optionsPosReady && optionsOpen) optionsRect.anchoredPosition = optionsHiddenPos; if (optionsGroup != null && optionsOpen) optionsGroup.alpha = 0f; optionsRoutine = StartCoroutine(SlideOptions(optionsOpen)); }
    private void SetZones(bool on) { if (zoneContainer != null) zoneContainer.SetActive(on); foreach (var b in zoneButtons) if (b != null) b.gameObject.SetActive(on); }
    private List<ClueData> GetCluesForZone(InspectionZone zone) => model.clues.FindAll(x => x.zone == zone);
    private bool HasCluesForZone(InspectionZone zone) => model.clues.Exists(x => x.zone == zone);
    private bool IsZoneFullyInspected(InspectionZone zone)
    {
        var clues = GetCluesForZone(zone);
        if (clues.Count == 0) return false;
        foreach (var clue in clues) if (!inspectedClues.Contains(clue)) return false;
        return true;
    }
    private void ApplyZoneLayout()
    {
        if (zoneContainer == null && zoneButtons.Count > 0 && zoneButtons[0] != null && zoneButtons[0].transform.parent != null) zoneContainer = zoneButtons[0].transform.parent.gameObject;
        if (zoneContainer != null) { if (!zoneContainer.activeSelf) Debug.LogWarning("InspectionManager: ZoneContainer был выключен в сцене, включаю его — иначе кнопки зон не ловят клики"); zoneContainer.SetActive(true); }
        else Debug.LogWarning("InspectionManager: ZoneContainer не назначен в Inspector — если родитель кнопок зон выключен, клики не дойдут до OnZoneClicked");
        for (int i = 0; i < zoneButtons.Count; i++)
        {
            var btn = zoneButtons[i];
            if (btn == null) continue;
            var zone = (InspectionZone)i;
            var entry = GetZoneEntry(zone);
            if (entry == null || entry.width <= 0f || entry.height <= 0f) { btn.gameObject.SetActive(false); continue; }
            if (zone != InspectionZone.Mirror && !HasCluesForZone(zone)) { btn.gameObject.SetActive(false); continue; }
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(entry.x / 1920f, entry.y / 1080f);
            rt.anchorMax = new Vector2((entry.x + entry.width) / 1920f, (entry.y + entry.height) / 1080f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = btn.GetComponent<Image>();
            if (img == null) img = btn.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.937f, 0.769f, 0.07f); img.raycastTarget = true;
            if (btn.GetComponent<ZoneHover>() == null) btn.gameObject.AddComponent<ZoneHover>();
            btn.interactable = !dialogueVisible;
            btn.gameObject.SetActive(true);
        }
        var ordered = new List<Button>(zoneButtons);
        ordered.Sort((a, b) => ZoneArea(b).CompareTo(ZoneArea(a)));
        foreach (var b in ordered) if (b != null && b.gameObject.activeSelf) b.transform.SetAsLastSibling();
    }
    private ZoneLayoutEntry GetZoneEntry(InspectionZone zone)
    {
        if (card == null || card.zoneLayout == null || card.zoneLayout.Count == 0) return DefaultZoneEntry(zone);
        return card.zoneLayout.Find(x => x.zone == zone);
    }
    private float ZoneArea(Button btn)
    {
        if (btn == null) return 0f;
        int idx = zoneButtons.IndexOf(btn);
        if (idx < 0) return 0f;
        var e = GetZoneEntry((InspectionZone)idx);
        return e == null ? 0f : Mathf.Abs(e.width * e.height);
    }
    private ZoneLayoutEntry DefaultZoneEntry(InspectionZone zone)
    {
        switch (zone)
        {
            case InspectionZone.Face: return new ZoneLayoutEntry { zone = zone, x = 810f, y = 670f, width = 300f, height = 260f };
            case InspectionZone.Hands: return new ZoneLayoutEntry { zone = zone, x = 690f, y = 300f, width = 540f, height = 220f };
            case InspectionZone.Shoes: return new ZoneLayoutEntry { zone = zone, x = 770f, y = 20f, width = 380f, height = 150f };
            case InspectionZone.Clothes: return new ZoneLayoutEntry { zone = zone, x = 650f, y = 320f, width = 620f, height = 430f };
            case InspectionZone.Items: return new ZoneLayoutEntry { zone = zone, x = 1000f, y = 370f, width = 270f, height = 150f };
            case InspectionZone.Mirror: return new ZoneLayoutEntry { zone = zone, x = 1500f, y = 490f, width = 270f, height = 430f };
            default: return null;
        }
    }
    private void ShowThoughtInDialogue(string t) { ShowDialogueText(t); }
    private void ShowDialogueText(string t)
    {
        if (string.IsNullOrEmpty(t)) { HideDialoguePanel(); return; }
        if (answerText != null) answerText.text = t;
        SetJournalVisible(false);
        SetSceneBlocked(true);
        if (dialogueFadeRoutine != null) StopCoroutine(dialogueFadeRoutine);
        dialogueFadeRoutine = StartCoroutine(FadeDialogue(true));
        if (dialogueHideRoutine != null) StopCoroutine(dialogueHideRoutine);
        dialogueHideRoutine = StartCoroutine(HideDialogueAfterDelay());
    }
    public void CloseDialogue() { HideDialoguePanel(); }
    private void HideDialoguePanel()
    {
        if (dialogueHideRoutine != null) { StopCoroutine(dialogueHideRoutine); dialogueHideRoutine = null; }
        if (!dialogueVisible && (dialoguePanel == null || !dialoguePanel.activeSelf)) { SetSceneBlocked(false); SetJournalVisible(true); return; }
        if (dialogueFadeRoutine != null) StopCoroutine(dialogueFadeRoutine);
        dialogueFadeRoutine = StartCoroutine(FadeDialogue(false));
    }
    private IEnumerator FadeDialogue(bool show)
    {
        if (dialoguePanel == null) { dialogueVisible = show; if (!show) { SetSceneBlocked(false); SetJournalVisible(true); } dialogueFadeRoutine = null; yield break; }
        if (show) { dialoguePanel.SetActive(true); dialogueVisible = true; }
        if (dialogueGroup == null) { if (!show) { dialoguePanel.SetActive(false); dialogueVisible = false; SetSceneBlocked(false); SetJournalVisible(true); } dialogueFadeRoutine = null; yield break; }
        float from = dialogueGroup.alpha; float to = show ? 1f : 0f; float t = 0f; float dur = 0.3f;
        dialogueGroup.interactable = show; dialogueGroup.blocksRaycasts = show;
        while (t < dur) { t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur)); dialogueGroup.alpha = Mathf.Lerp(from, to, k); yield return null; }
        dialogueGroup.alpha = to;
        if (!show) { dialoguePanel.SetActive(false); dialogueVisible = false; SetSceneBlocked(false); SetJournalVisible(true); }
        dialogueFadeRoutine = null;
    }
    private void SetSceneBlocked(bool blocked)
    {
        if (dialogueBlocker != null) dialogueBlocker.SetActive(blocked);
        foreach (var b in zoneButtons)
        {
            if (b == null) continue;
            b.interactable = !blocked;
            // interactable=false не отключает Raycast: заблокированная зона сама глушила клик
            // и не давала ему дойти до DialogueBlocker. Поэтому raycast тоже переключаем.
            var img = b.GetComponent<Image>();
            if (img != null) img.raycastTarget = !blocked;
        }
        if (dialogueToggleButton != null) dialogueToggleButton.interactable = !blocked;
    }
    private IEnumerator HideDialogueAfterDelay()
    {
        yield return new WaitForSeconds(dialogueHideDelay);
        dialogueHideRoutine = null;
        if (optionsOpen) yield break;
        HideDialoguePanel();
    }
    private void SetJournalVisible(bool visible)
    {
        if (journalUI != null) journalUI.SetJournalIconVisible(visible);
    }
    public void OnZoneClicked(InspectionZone zone)
    {
        Debug.Log("InspectionManager: клик по зоне " + zone + ", active=" + active + ", card=" + (card != null ? card.passengerName : "null") + ", dialogueVisible=" + dialogueVisible);
        if (!active || card == null || model == null) { Debug.LogError("InspectionManager: осмотр не активен — BeginTrip не был вызван или уже был EndTrip. Проверь ссылку Inspection в ShiftManager."); return; }
        var clues = GetCluesForZone(zone);
        Debug.Log("InspectionManager: зона " + zone + ", улик в текущей модели: " + clues.Count + ", модель fake=" + (model == card.fakeModel));
        if (clues.Count == 0) Debug.LogWarning("InspectionManager: в текущей модели нет улик зоны " + zone + " — заполни Clues в " + (model == card.fakeModel ? "Fake Model" : "Real Model") + " карточки " + card.passengerName);
        if (clues.Count == 0) { if (zone == InspectionZone.Mirror) ShowThoughtInDialogue("В зеркале он выглядит так же."); return; }
        ClueData clue = null;
        foreach (var c in clues) if (!inspectedClues.Contains(c)) { clue = c; break; }
        if (clue == null) { ShowThoughtInDialogue(clues[clues.Count - 1].thoughtText); return; }
        if (string.IsNullOrEmpty(clue.thoughtText)) Debug.LogError("InspectionManager: у улики '" + clue.zoneName + "' зоны " + zone + " пустой Thought Text в карточке " + card.passengerName + " — мысль не покажется");
        if (JournalManager.Instance == null) { Debug.LogError("InspectionManager: JournalManager.Instance == null — объекта JournalManager нет в сцене, запись в журнал невозможна"); return; }
        if (!JournalManager.Instance.IsShiftActive) Debug.LogError("InspectionManager: JournalManager.IsShiftActive == false — BeginShift не был вызван, AddClue молча выйдет");
        ShowThoughtInDialogue(clue.thoughtText);
        inspectedClues.Add(clue);
        JournalManager.Instance.AddClue(card, clue);
        Debug.Log("InspectionManager: улика записана: [" + clue.zoneName + "] " + clue.thoughtText + ", HasUnread=" + JournalManager.Instance.HasUnread);
        if (clue.type == ClueType.TrueClue) FoundTruth += clue.truthValue;
        if (clue.linkedQuestion != null && clue.linkedQuestion.options != null && clue.linkedQuestion.options.Count > 0)
        { foreach (var o in clue.linkedQuestion.options) if (!availableQuestions.Contains(o)) availableQuestions.Add(o); RefreshOptions(); }
        { var btn = zoneButtons[(int)zone]; if (btn != null) { var hover = btn.GetComponent<ZoneHover>(); if (hover != null) hover.Flash(); } }
    }
    private void RefreshOptions()
    {
        RefreshStrip();
        if (dialogueToggleText != null && !optionsOpen) dialogueToggleText.text = "▲ Вопросы";
        while (optionButtons.Count < availableQuestions.Count && optionButtons.Count > 0 && optionButtons[0] != null)
        {
            var clone = Instantiate(optionButtons[0].gameObject, optionsContainer.transform);
            optionButtons.Add(clone.GetComponent<Button>());
        }
        for (int i = 0; i < optionButtons.Count; i++)
        {
            if (optionButtons[i] == null) continue;
            bool show = i < availableQuestions.Count;
            optionButtons[i].gameObject.SetActive(show);
            if (!show) continue;
            var q = availableQuestions[i];
            optionButtons[i].GetComponentInChildren<TMP_Text>().text = q.optionText;
            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnQuestion(q));
        }
    }
    private void OnQuestion(DialogueOption q)
    {
        optionsOpen = false;
        availableQuestions.Remove(q);
        if (optionsRoutine != null) StopCoroutine(optionsRoutine);
        optionsRoutine = StartCoroutine(SlideOptions(false));
        if (dialogueToggleText != null) dialogueToggleText.text = "▲ Вопросы";
        if (q.reactionSprite != null && shiftUI.passengerImage != null) shiftUI.passengerImage.sprite = q.reactionSprite;
        ShowDialogueText(q.answerText);
        RefreshOptions();
    }
}

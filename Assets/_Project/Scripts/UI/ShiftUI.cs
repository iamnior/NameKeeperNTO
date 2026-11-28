using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShiftUI : MonoBehaviour
{
    [Header("Чёрный фон и титул")]
    public CanvasGroup blackOverlay;
    public CanvasGroup titleStrip;
    public TMP_Text titleText;
    [Header("Кабина")]
    public Image passengerImage;
    [Tooltip("Невидимая заглушка поверх тела NPC: прозрачный Image, Raycast ON, без Button. Лежит выше LiftOutside и кнопок этажей, но ниже ZoneContainer — клик по персонажу не проходит сквозь него и случайно не выгоняет NPC")]
    public GameObject passengerBlocker;
    public TMP_Text greetingText;
    public TMP_Text thoughtText;
    [Header("Результаты")]
    public GameObject resultsPanel;
    public TMP_Text resultsTitle;
    public TMP_Text resultsText;
    public Button nextButton;
    public TMP_Text nextButtonText;
    public Button menuButton;

    private void Awake()
    {
        if (titleStrip != null) { titleStrip.alpha = 0f; titleStrip.gameObject.SetActive(false); }
        if (blackOverlay != null) { blackOverlay.alpha = 1f; blackOverlay.gameObject.SetActive(true); }
        // Пассажир — только картинка, клики должны проходить сквозь него в зоны осмотра.
        // Иначе полноэкранный PassengerImage перекрывает все зоны своим Raycast.
        if (passengerImage != null) passengerImage.raycastTarget = false;
        if (passengerBlocker != null)
        {
            var bimg = passengerBlocker.GetComponent<Image>();
            if (bimg == null) bimg = passengerBlocker.AddComponent<Image>();
            bimg.color = new Color(1f, 1f, 1f, 0f);
            bimg.raycastTarget = true;
            if (passengerBlocker.GetComponent<PassengerBlocker>() == null) passengerBlocker.AddComponent<PassengerBlocker>();
            passengerBlocker.SetActive(false);
        }
    }

    public IEnumerator FadeFromBlack(float dur = 1f)
    {
        blackOverlay.gameObject.SetActive(true);
        yield return Fade(blackOverlay, 1f, 0f, dur);
        blackOverlay.gameObject.SetActive(false);
    }
    public IEnumerator FadeToBlack(float dur = 1f)
    {
        blackOverlay.gameObject.SetActive(true);
        yield return Fade(blackOverlay, blackOverlay.alpha, 1f, dur);
    }
    public IEnumerator ShowTitle(string title)
    {
        if (titleStrip == null || titleText == null) yield break;
        titleText.text = title;
        titleStrip.alpha = 0f;
        yield return Fade(titleStrip, 0f, 1f, 0.6f);
        yield return new WaitForSeconds(1.8f);
        yield return Fade(titleStrip, 1f, 0f, 0.6f);
    }
    private IEnumerator Fade(CanvasGroup g, float from, float to, float dur)
    {
        if (g == null) yield break;
        g.gameObject.SetActive(true);
        g.interactable = false; g.blocksRaycasts = false;
        float t = 0f; g.alpha = from;
        while (t < dur) { t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur)); g.alpha = Mathf.Lerp(from, to, k); yield return null; }
        g.alpha = to;
        if (to <= 0f) g.gameObject.SetActive(false);
        else { g.interactable = true; g.blocksRaycasts = true; }
    }
    private Coroutine passengerFadeRoutine;
    public IEnumerator ShowPassenger(PassengerCard card, bool isFake)
    {
        if (passengerImage == null) yield break;
        if (passengerFadeRoutine != null) StopCoroutine(passengerFadeRoutine);
        Sprite s = card != null ? card.GetSprite(isFake) : null;
        passengerImage.raycastTarget = false;
        passengerImage.sprite = s;
        Color baseColor = s == null ? Color.gray : Color.white;
        passengerImage.gameObject.SetActive(card != null);
        if (passengerBlocker != null)
        {
            passengerBlocker.SetActive(card != null);
            if (card != null) ApplyBlockerRect(card);
        }
        if (card == null) yield break;
        passengerImage.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
        passengerFadeRoutine = StartCoroutine(FadePassenger(baseColor, 0.8f));
        yield return passengerFadeRoutine;
    }
    public IEnumerator ShowPassenger(PassengerCard card) { yield return ShowPassenger(card, false); }
    private IEnumerator FadePassenger(Color baseColor, float dur)
    {
        float t = 0f;
        while (t < dur) { t += Time.deltaTime; float k = Mathf.Clamp01(t / dur); passengerImage.color = new Color(baseColor.r, baseColor.g, baseColor.b, k); yield return null; }
        passengerImage.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f);
    }
    public void HidePassenger() { if (passengerFadeRoutine != null) { StopCoroutine(passengerFadeRoutine); passengerFadeRoutine = null; } if (passengerImage != null) passengerImage.gameObject.SetActive(false); if (passengerBlocker != null) passengerBlocker.SetActive(false); if (greetingText != null) greetingText.text = ""; }
    private void ApplyBlockerRect(PassengerCard card)
    {
        if (passengerBlocker == null || card == null) return;
        var rt = passengerBlocker.GetComponent<RectTransform>();
        if (rt == null) return;
        float x = card.blockerX, y = card.blockerY, w = card.blockerWidth, h = card.blockerHeight;
        if (w <= 0f || h <= 0f)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            bool any = false;
            if (card.zoneLayout != null)
            {
                foreach (var e in card.zoneLayout)
                {
                    if (e == null || e.zone == InspectionZone.Mirror || e.width <= 0f || e.height <= 0f) continue;
                    minX = Mathf.Min(minX, e.x); minY = Mathf.Min(minY, e.y);
                    maxX = Mathf.Max(maxX, e.x + e.width); maxY = Mathf.Max(maxY, e.y + e.height);
                    any = true;
                }
            }
            if (!any) { x = 650f; y = 20f; w = 620f; h = 910f; }
            else { x = minX; y = minY; w = maxX - minX; h = maxY - minY; }
        }
        // По координатам напрямую, без якорей: левый нижний угол (0,0), Pivot (0,0).
        // Масштаб родителя учитываем, чтобы 1920x1080 из карточки совпадали с реальным Canvas.
        var parentRt = rt.parent as RectTransform;
        float sx = 1f, sy = 1f;
        if (parentRt != null && parentRt.rect.width > 0f && parentRt.rect.height > 0f)
        {
            sx = parentRt.rect.width / 1920f;
            sy = parentRt.rect.height / 1080f;
        }
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(x * sx, y * sy);
        rt.sizeDelta = new Vector2(w * sx, h * sy);
        Debug.Log("ShiftUI.ApplyBlockerRect: " + card.passengerName + " x=" + x + " y=" + y + " w=" + w + " h=" + h + " -> pos=" + rt.anchoredPosition + " size=" + rt.sizeDelta + " parent=" + (parentRt != null ? parentRt.rect.size.ToString() : "null"));
    }
    public void SetGreeting(string t) { if (greetingText != null) greetingText.text = t ?? ""; }
    public IEnumerator ShowThought(string t, float sec = 3f)
    {
        if (thoughtText == null) yield break;
        thoughtText.text = t; thoughtText.gameObject.SetActive(true);
        yield return new WaitForSeconds(sec);
        thoughtText.gameObject.SetActive(false);
    }
    public void ShowResults(string title, string body, string nextLabel, System.Action onNext, System.Action onMenu)
    {
        if (resultsPanel == null) { Debug.Log("ShiftUI: экран результатов ещё не собран в сцене, переход без панели: " + title); onNext?.Invoke(); return; }
        resultsPanel.SetActive(true);
        resultsTitle.text = title; resultsText.text = body; nextButtonText.text = nextLabel;
        nextButton.onClick.RemoveAllListeners(); menuButton.onClick.RemoveAllListeners();
        nextButton.onClick.AddListener(() => onNext?.Invoke());
        menuButton.onClick.AddListener(() => onMenu?.Invoke());
    }
    public void HideResults() { if (resultsPanel != null) resultsPanel.SetActive(false); }
}
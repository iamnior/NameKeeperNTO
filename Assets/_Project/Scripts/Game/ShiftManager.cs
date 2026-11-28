using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ShiftManager : MonoBehaviour
{
    public static ShiftManager Instance { get; private set; }
    public List<ShiftData> allShifts = new List<ShiftData>();
    [Header("Связи")]
    public ShiftUI shiftUI;
    public InspectionManager inspection;
    public GameObject menuPanel;
    [Header("Поездка")]
    public float pauseBetweenTrips = 1.5f;
    [Header("Терпение пассажира — стрелка указателя этажей над кнопками")]
    [Tooltip("Корень индикатора в сцене (окошко указателя), включается на время поездки")]
    public GameObject patienceRoot;
    [Tooltip("Отдельная стрелка указателя: Pivot снизу по центру, в начале смотрит в правый сектор, к концу уходит в левый")]
    public RectTransform patienceArrow;
    [Tooltip("Подсветка самого окошка указателя: кремовая в начале, оранжевая в конце")]
    public Image patienceDial;
    public float patienceArrowAngle = 55f;
    public List<Button> decisionButtons = new List<Button>();
    public int Trust { get; private set; } = 50;
    public int Truth { get; private set; }
    private int shiftIndex, tripIndex;
    private ShiftData currentShift;
    private ShiftTrip currentTrip;
    private PassengerModel currentModel;
    private bool decisionMade;
    private DecisionType lastDecision;
    private List<ConsequenceEffect> pendingEffects = new List<ConsequenceEffect>();
    private List<string> resultsThisShift = new List<string>();
    private int trustAtShiftStart, truthAtShiftStart;
    private void Awake() { if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this; }
    private void Start()
    {
        // Игровая сцена стартует сама, меню — отдельная сцена MainMenu.
        // Старые 3 кнопки решения больше не используются: решения — через кнопки этажей и LiftOutside.
        SetDecisions(false);
        StartGame();
    }
    public void StartGame() { Trust = 50; Truth = 0; shiftIndex = 0; pendingEffects.Clear(); if (menuPanel != null) menuPanel.SetActive(false); StartCoroutine(RunShift()); }
    public void ToMenu() { StopAllCoroutines(); shiftUI.HideResults(); shiftUI.HidePassenger(); if (patienceRoot != null) patienceRoot.SetActive(false); JournalManager.Instance.EndShift(); SceneManager.LoadScene("MainMenu"); }
    private IEnumerator RunShift()
    {
        currentShift = allShifts[shiftIndex];
        tripIndex = 0;
        resultsThisShift.Clear();
        trustAtShiftStart = Trust;
        truthAtShiftStart = Truth;
        JournalManager.Instance.BeginShift(currentShift.shiftNumber);
        shiftUI.HideResults();
        yield return new WaitForSeconds(0.4f);
        yield return shiftUI.FadeFromBlack(1.8f);
        yield return shiftUI.ShowTitle("Смена " + currentShift.shiftNumber);
        ApplyPendingEffects();
        while (tripIndex < currentShift.trips.Count) { yield return RunTrip(); tripIndex++; if (tripIndex < currentShift.trips.Count) yield return new WaitForSeconds(pauseBetweenTrips); }
        JournalManager.Instance.EndShift();
        yield return shiftUI.FadeToBlack(1f);
        ShowResultsScreen();
    }
    private IEnumerator RunTrip()
    {
        currentTrip = currentShift.trips[tripIndex];
        JournalManager.Instance.SetTrip(tripIndex + 1);
        decisionMade = false;
        yield return new WaitForSeconds(0.8f);
        if (currentTrip.isCoatEvent) { shiftUI.SetGreeting(currentTrip.coatEventText); yield return new WaitForSeconds(3f); yield break; }
        currentModel = currentTrip.card.GetModel(currentTrip.isFake);
        yield return shiftUI.ShowPassenger(currentTrip.card, currentTrip.isFake);
        inspection.BeginTrip(currentTrip.card, currentModel);
        SetDecisions(true);
        float duration = GetTripDuration();
        float t = duration;
        SetPatience(t, duration);
        while (!decisionMade && t > 0f) { t -= Time.deltaTime; SetPatience(t, duration); yield return null; }
        if (!decisionMade) lastDecision = DecisionType.KickOut;
        SetDecisions(false);
        if (patienceRoot != null) patienceRoot.SetActive(false);
        inspection.EndTrip();
        ScoreTrip(lastDecision);
        shiftUI.HidePassenger();
    }
    public void MakeDecision(DecisionType d) { if (decisionMade) return; lastDecision = d; decisionMade = true; }
    public void MakeFloorDecision(int floor) { if (currentTrip == null || currentTrip.card == null) return; MakeDecision(floor == currentTrip.card.floor ? DecisionType.ToOwnFloor : DecisionType.ToOtherFloor); }
    private float GetTripDuration()
    {
        float min = Mathf.Clamp(currentShift.patienceMin, 60f, 90f);
        float max = Mathf.Clamp(currentShift.patienceMax, 60f, 90f);
        if (max < min) max = min;
        return Random.Range(min, max);
    }
    private void SetPatience(float remaining, float duration)
    {
        if (patienceRoot != null) patienceRoot.SetActive(true);
        if (duration <= 0f) return;
        float k = Mathf.Clamp01(remaining / duration);
        if (patienceArrow != null)
        {
            float angle = Mathf.Lerp(-patienceArrowAngle, patienceArrowAngle, k);
            if (k < 0.25f) angle += Mathf.Sin(Time.time * 30f) * 1.5f * (1f - k / 0.25f);
            patienceArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
        if (patienceDial != null)
        {
            Color dial = k > 0.25f ? new Color(1f, 0.937f, 0.769f, 0.25f) : Color.Lerp(new Color(0.9f, 0.35f, 0.2f, 0.55f), new Color(1f, 0.72f, 0.35f, 0.35f), k / 0.25f);
            patienceDial.color = dial;
        }
    }
    private void SetDecisions(bool on) { foreach (var b in decisionButtons) if (b != null) b.gameObject.SetActive(on); }
    private void ScoreTrip(DecisionType d)
    {
        Truth += inspection.FoundTruth;
        bool fake = currentTrip.isFake;
        int delta; bool correct;
        if (!fake) { correct = d == DecisionType.ToOwnFloor; delta = d == DecisionType.ToOwnFloor ? 10 : d == DecisionType.ToOtherFloor ? -5 : -15; }
        else { correct = d == DecisionType.KickOut; delta = d == DecisionType.KickOut ? 10 : d == DecisionType.ToOtherFloor ? 5 : -15; }
        Trust = Mathf.Clamp(Trust + delta, 0, 100);
        string who = fake ? "двойник" : "настоящий";
        string act = d == DecisionType.ToOwnFloor ? "довёз на свой этаж" : d == DecisionType.ToOtherFloor ? "довёз на другой этаж" : "выгнал";
        resultsThisShift.Add(currentTrip.card.passengerName + " — " + who + ", " + act + ": " + (correct ? "верно" : "ошибка") + ", Доверие " + (delta >= 0 ? "+" : "") + delta);
        if (fake && d == DecisionType.ToOwnFloor && currentModel.consequence.replacementConfirmed)
            foreach (var e in currentModel.consequence.effects) { if (e.timing == ConsequenceTiming.NextShift) pendingEffects.Add(e); else ApplyEffect(e); }
    }
    private void ApplyPendingEffects() { foreach (var e in pendingEffects) ApplyEffect(e); pendingEffects.Clear(); }
    private void ApplyEffect(ConsequenceEffect e)
    {
        if (e.type == ConsequenceType.Announcement) JournalManager.Instance.AddAnnouncement(e.effectText ?? "", "");
    }
    private void ShowResultsScreen()
    {
        bool last = shiftIndex >= allShifts.Count - 1;
        string body = string.Join(System.Environment.NewLine, resultsThisShift) + System.Environment.NewLine + System.Environment.NewLine + "Доверие: " + trustAtShiftStart + " -> " + Trust + System.Environment.NewLine + "Правда за смену: +" + (Truth - truthAtShiftStart);
        shiftUI.ShowResults("Смена " + currentShift.shiftNumber + " завершена", body, last ? "Завершить демо" : "Следующая смена", () => { shiftUI.HideResults(); if (last) ToMenu(); else { shiftIndex++; StartCoroutine(RunShift()); } }, ToMenu);
    }

}

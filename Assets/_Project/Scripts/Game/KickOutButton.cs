using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KickOutButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Image самого LiftOutside, при наведении подсвечивается кремовым")]
    public Image outsideImage;
    [Tooltip("Объект-подсказка: стрелка + TMP_Text «Выгнать», в начале выключен")]
    public GameObject hint;
    public ShiftManager shiftManager;
    private Button button;
    private Color baseColor;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (outsideImage != null) baseColor = outsideImage.color;
        if (hint != null) hint.SetActive(false);
        if (button != null) { button.transition = Selectable.Transition.None; button.onClick.AddListener(OnClicked); }
    }
    public void OnPointerEnter(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        if (outsideImage != null) outsideImage.color = new Color(1f, 0.937f, 0.769f, baseColor.a);
        if (hint != null) hint.SetActive(true);
    }
    public void OnPointerExit(PointerEventData e) { ResetVisual(); }
    private void ResetVisual() { if (outsideImage != null) outsideImage.color = baseColor; if (hint != null) hint.SetActive(false); }
    private void OnClicked() { ResetVisual(); if (shiftManager == null) shiftManager = FindAnyObjectByType<ShiftManager>(); if (shiftManager != null) shiftManager.MakeDecision(DecisionType.KickOut); }
    private void OnDisable() { ResetVisual(); }
}
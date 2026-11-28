using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ElevatorButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public int floor = 1;

    [Header("Три состояния кнопки")]
    [Tooltip("1 — Обычное состояние (покой)")]
    public Sprite normalSprite;
    [Tooltip("2 — Наведение")]
    public Sprite hoverSprite;
    [Tooltip("3 — Нажатие, остаётся до конца поездки")]
    public Sprite pressedSprite;

    public ShiftManager shiftManager;
    private Button button;
    private Image img;
    private bool pressed;
    private bool hovered;

    private void Awake()
    {
        button = GetComponent<Button>();
        img = GetComponent<Image>();
        if (img != null)
        {
            img.sprite = normalSprite;
            img.color = Color.white;
            img.raycastTarget = true;
        }
        if (button != null)
        {
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OnClicked);
        }
    }

    private void OnEnable() { ResetButton(); }

    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        if (pressed) return;
        if (button != null && !button.interactable) return;
        if (img != null && hoverSprite != null) img.sprite = hoverSprite;
    }

    public void OnPointerExit(PointerEventData e)
    {
        hovered = false;
        if (pressed) return;
        if (img != null) img.sprite = normalSprite;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        if (img != null && pressedSprite != null) img.sprite = pressedSprite;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pressed) return;
        if (img != null) img.sprite = hovered && hoverSprite != null ? hoverSprite : normalSprite;
    }

    private void OnClicked()
    {
        if (pressed) return;
        pressed = true;
        if (img != null && pressedSprite != null) img.sprite = pressedSprite;
        if (shiftManager == null) shiftManager = FindAnyObjectByType<ShiftManager>();
        if (shiftManager != null) shiftManager.MakeFloorDecision(floor);
    }

    public void ResetButton()
    {
        pressed = false;
        hovered = false;
        if (img != null) img.sprite = normalSprite;
    }

    private void OnDisable() { ResetButton(); }
}

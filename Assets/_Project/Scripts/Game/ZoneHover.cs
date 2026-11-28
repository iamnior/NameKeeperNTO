using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ZoneHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float idleAlpha = 0.07f;
    public float hoverAlpha = 0.32f;
    public float flashAlpha = 0.45f;
    private Image img;
    private Button btn;
    private bool hovered;
    private Coroutine flashRoutine;
    private static readonly Color Cream = new Color(1f, 0.937f, 0.769f, 1f);

    private void Awake()
    {
        img = GetComponent<Image>();
        btn = GetComponent<Button>();
        SetIdle();
    }
    private void SetAlpha(float a) { if (img == null) img = GetComponent<Image>(); if (img != null) img.color = new Color(Cream.r, Cream.g, Cream.b, a); }
    public void SetIdle() { hovered = false; SetAlpha(idleAlpha); }
    public void OnPointerEnter(PointerEventData e) { if (btn != null && !btn.interactable) return; if (flashRoutine != null) return; hovered = true; SetAlpha(hoverAlpha); }
    public void OnPointerExit(PointerEventData e) { hovered = false; if (flashRoutine == null) SetAlpha(idleAlpha); }
    public void Flash() { if (flashRoutine != null) StopCoroutine(flashRoutine); flashRoutine = StartCoroutine(FlashRoutine()); }
    private IEnumerator FlashRoutine() { SetAlpha(flashAlpha); yield return new WaitForSeconds(0.15f); SetAlpha(hovered ? hoverAlpha : idleAlpha); flashRoutine = null; }
    private void OnDisable() { if (flashRoutine != null) { StopCoroutine(flashRoutine); flashRoutine = null; } hovered = false; SetAlpha(idleAlpha); }
}

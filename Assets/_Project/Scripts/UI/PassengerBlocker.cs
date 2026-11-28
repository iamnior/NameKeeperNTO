using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PassengerBlocker : MonoBehaviour
{
    private void Awake()
    {
        var img = GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = GetComponent<Button>();
        if (btn != null) Destroy(btn);
    }
}

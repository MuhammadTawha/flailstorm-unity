using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Makes a button feel alive: it grows and lights up when hovered or selected
// (mouse, keyboard or gamepad), squashes when pressed, and plays sounds.
public class UIButtonFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    public Image background;
    public Image glow;
    public TMP_Text label;
    public Color normalColor = new Color(0.06f, 0.08f, 0.16f, 0.9f);
    public Color hoverColor = new Color(0.13f, 0.9f, 1f, 1f);
    public Color normalTextColor = Color.white;
    public Color hoverTextColor = new Color(0.03f, 0.04f, 0.1f);
    public float hoverScale = 1.06f;
    public bool isBackButton = false;

    Button button;
    bool hovered;
    bool pressed;
    float highlight;

    void Awake()
    {
        button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(PlayClickSound);
    }

    void OnDisable()
    {
        hovered = false;
        pressed = false;
        highlight = 0f;
        transform.localScale = Vector3.one;
        Refresh();
    }

    void PlayClickSound()
    {
        AudioManager.Play(isBackButton ? Sfx.UIBack : Sfx.UIClick, 0.9f, 1f, 0f);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        hovered = true;
        AudioManager.Play(Sfx.UIHover, 0.5f);
        // Mouse hover also selects, so keyboard/gamepad continue from here
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }

    public void OnSelect(BaseEventData e)
    {
        if (!hovered) AudioManager.Play(Sfx.UIHover, 0.4f);
        hovered = true;
    }

    public void OnDeselect(BaseEventData e) { hovered = false; }

    void Update()
    {
        bool interactable = button == null || button.interactable;
        float target = hovered && interactable ? 1f : 0f;
        highlight = Mathf.MoveTowards(highlight, target, Time.unscaledDeltaTime * 8f);

        float scale = Mathf.Lerp(1f, hoverScale, highlight);
        if (pressed) scale *= 0.94f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, Time.unscaledDeltaTime * 18f);

        Refresh();
    }

    void Refresh()
    {
        if (background != null) background.color = Color.Lerp(normalColor, hoverColor, highlight);
        if (label != null) label.color = Color.Lerp(normalTextColor, hoverTextColor, highlight);
        if (glow != null)
        {
            Color g = hoverColor;
            g.a = highlight * 0.6f;
            glow.color = g;
        }
    }
}

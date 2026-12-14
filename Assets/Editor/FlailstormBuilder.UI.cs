using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Small helpers to build uGUI layouts from code.
// Positions are in pixels on a 1920 x 1080 reference canvas.
public static partial class FlailstormBuilder
{
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    static readonly Vector2 TopRight = new Vector2(1f, 1f);
    static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
    static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
    static readonly Vector2 MiddleRight = new Vector2(1f, 0.5f);

    static Canvas MakeCanvas(string name, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler s = go.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    static void MakeEventSystem()
    {
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    static RectTransform UIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // Anchors the rect to one point of its parent (anchor) and sets pivot, position and size
    static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = Center;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = Place(UIObject(name, parent), anchor, pivot, pos, size);
        Image i = rt.gameObject.AddComponent<Image>();
        i.sprite = sprite;
        i.color = color;
        i.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
        return i;
    }

    static Image FullImage(Transform parent, string name, Sprite sprite, Color color)
    {
        Image i = Img(parent, name, sprite, color, Center, Center, Vector2.zero, Vector2.zero);
        Stretch(i.rectTransform);
        return i;
    }

    static Image Bar(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Image.FillMethod method = Image.FillMethod.Horizontal)
    {
        Image i = Img(parent, name, spWhite, color, anchor, pivot, pos, size);
        i.type = Image.Type.Filled;
        i.fillMethod = method;
        i.fillOrigin = 0;
        i.fillAmount = 1f;
        return i;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, float spacing = 0f)
    {
        RectTransform rt = Place(UIObject(name, parent), anchor, pivot, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    static CanvasGroup Group(GameObject go, float alpha = 1f)
    {
        CanvasGroup g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        g.alpha = alpha;
        return g;
    }

    // A dark rounded panel with a thin glowing outline
    static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color outline)
    {
        // Children are drawn in order: glow first (behind), then background, then outline
        RectTransform rt = Place(UIObject(name, parent), anchor, pivot, pos, size);
        Img(rt, "Glow", spGlow, new Color(outline.r, outline.g, outline.b, 0.18f), Center, Center, Vector2.zero, size + new Vector2(90f, 90f));
        Image bg = FullImage(rt, "Background", spRounded, Palette.Panel);
        bg.raycastTarget = true;   // blocks clicks reaching things behind the panel
        FullImage(rt, "Outline", spOutline, new Color(outline.r, outline.g, outline.b, 0.85f));
        return rt;
    }

    // A styled button: glow + dark rounded background + outline + label.
    // UIButtonFX animates it on hover/press and plays the sounds.
    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
        UnityAction onClick, Color accent, bool back = false, float fontSize = 34f)
    {
        RectTransform rt = Place(UIObject(name, parent), anchor, pivot, pos, size);
        Image glow = Img(rt, "Glow", spGlow, new Color(accent.r, accent.g, accent.b, 0f), Center, Center, Vector2.zero, size + new Vector2(70f, 70f));
        Image bg = Img(rt, "Background", spRounded, Palette.Panel, Center, Center, Vector2.zero, Vector2.zero);
        Stretch(bg.rectTransform);
        bg.raycastTarget = true;
        Image outline = FullImage(rt, "Outline", spOutline, new Color(accent.r, accent.g, accent.b, 0.9f));
        TextMeshProUGUI t = Text(rt, "Label", label, fontTitle, fontSize, Color.white, TextAlignmentOptions.Center, Center, Center, Vector2.zero, size, 8f);

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;
        if (onClick != null) UnityEventTools.AddPersistentListener(b.onClick, onClick);

        UIButtonFX fx = rt.gameObject.AddComponent<UIButtonFX>();
        fx.background = bg;
        fx.glow = glow;
        fx.label = t;
        fx.normalColor = Palette.Panel;
        fx.hoverColor = accent;
        fx.isBackButton = back;
        return b;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, float width, UnityAction<float> onChange)
    {
        RectTransform rt = Place(UIObject(name, parent), Center, Center, pos, new Vector2(width, 40f));
        Image track = Img(rt, "Track", spPill, new Color(1f, 1f, 1f, 0.1f), Center, Center, Vector2.zero, new Vector2(width, 14f));

        RectTransform fillArea = UIObject("Fill Area", rt);
        Stretch(fillArea);
        fillArea.offsetMin = new Vector2(7f, 13f);
        fillArea.offsetMax = new Vector2(-7f, -13f);
        Image fill = Img(fillArea, "Fill", spPill, Palette.Cyan, Center, Center, Vector2.zero, Vector2.zero);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        fill.rectTransform.offsetMin = new Vector2(-7f, 0f);
        fill.rectTransform.offsetMax = new Vector2(7f, 0f);

        RectTransform handleArea = UIObject("Handle Area", rt);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(14f, 0f);
        handleArea.offsetMax = new Vector2(-14f, 0f);
        Image handle = Img(handleArea, "Handle", spCircle, Color.white, Center, Center, Vector2.zero, new Vector2(34f, 34f));
        handle.raycastTarget = true;
        handle.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        handle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        handle.rectTransform.sizeDelta = new Vector2(34f, 0f);

        Slider s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.value = 0.7f;
        ColorBlock cb = s.colors;
        cb.highlightedColor = Palette.Cyan;
        cb.selectedColor = Palette.Cyan;
        cb.pressedColor = Palette.Magenta;
        s.colors = cb;
        track.raycastTarget = true;
        UnityEventTools.AddPersistentListener(s.onValueChanged, onChange);
        return s;
    }

    static Toggle MakeToggle(Transform parent, string name, Vector2 pos, UnityAction<bool> onChange)
    {
        RectTransform rt = Place(UIObject(name, parent), Center, Center, pos, new Vector2(52f, 52f));
        Image box = Img(rt, "Box", spRounded, new Color(1f, 1f, 1f, 0.1f), Center, Center, Vector2.zero, new Vector2(52f, 52f));
        box.raycastTarget = true;
        Img(rt, "Outline", spOutline, Palette.Cyan, Center, Center, Vector2.zero, new Vector2(52f, 52f));
        Image check = Img(rt, "Check", spRounded, Palette.Cyan, Center, Center, Vector2.zero, new Vector2(30f, 30f));

        Toggle t = rt.gameObject.AddComponent<Toggle>();
        t.targetGraphic = box;
        t.graphic = check;
        t.isOn = true;
        ColorBlock cb = t.colors;
        cb.highlightedColor = new Color(0.6f, 0.95f, 1f);
        cb.selectedColor = new Color(0.6f, 0.95f, 1f);
        t.colors = cb;
        UnityEventTools.AddPersistentListener(t.onValueChanged, onChange);
        return t;
    }

    // Settings panel shared by the main menu and the pause menu
    static SettingsMenu BuildSettings(Transform canvas)
    {
        GameObject controller = UIObject("Settings", canvas).gameObject;
        Stretch(controller.GetComponent<RectTransform>());
        SettingsMenu menu = controller.AddComponent<SettingsMenu>();

        RectTransform panel = Panel(controller.transform, "SettingsPanel", Center, Center, Vector2.zero, new Vector2(820f, 640f), Palette.Cyan);
        Group(panel.gameObject);
        AddAnimator(panel.gameObject, panelAnimator, true);
        menu.panel = panel.gameObject;

        Text(panel, "Title", "SETTINGS", fontTitle, 56, Color.white, TextAlignmentOptions.Center, TopCenter, TopCenter, new Vector2(0f, -40f), new Vector2(700f, 80f), 14f)
            .fontSharedMaterial = titleGlowCyan;

        float x0 = -330f;
        Text(panel, "MusicLabel", "MUSIC", fontTitle, 30, Palette.Muted, TextAlignmentOptions.Left, Center, MiddleLeft, new Vector2(x0, 150f), new Vector2(260f, 50f), 6f);
        menu.musicSlider = MakeSlider(panel, "MusicSlider", new Vector2(60f, 150f), 360f, menu.OnMusicChanged);
        menu.musicValue = Text(panel, "MusicValue", "70%", fontMono, 28, Color.white, TextAlignmentOptions.Right, Center, MiddleRight, new Vector2(330f, 150f), new Vector2(100f, 50f));

        Text(panel, "SfxLabel", "EFFECTS", fontTitle, 30, Palette.Muted, TextAlignmentOptions.Left, Center, MiddleLeft, new Vector2(x0, 60f), new Vector2(260f, 50f), 6f);
        menu.sfxSlider = MakeSlider(panel, "SfxSlider", new Vector2(60f, 60f), 360f, menu.OnSfxChanged);
        menu.sfxValue = Text(panel, "SfxValue", "80%", fontMono, 28, Color.white, TextAlignmentOptions.Right, Center, MiddleRight, new Vector2(330f, 60f), new Vector2(100f, 50f));

        Text(panel, "FullLabel", "FULLSCREEN", fontTitle, 30, Palette.Muted, TextAlignmentOptions.Left, Center, MiddleLeft, new Vector2(x0, -30f), new Vector2(360f, 50f), 6f);
        menu.fullscreenToggle = MakeToggle(panel, "FullscreenToggle", new Vector2(304f, -30f), menu.OnFullscreenChanged);

        Text(panel, "ShakeLabel", "SCREEN SHAKE", fontTitle, 30, Palette.Muted, TextAlignmentOptions.Left, Center, MiddleLeft, new Vector2(x0, -120f), new Vector2(360f, 50f), 6f);
        menu.shakeToggle = MakeToggle(panel, "ShakeToggle", new Vector2(304f, -120f), menu.OnShakeChanged);

        menu.backButton = MakeButton(panel, "BackButton", "BACK", BottomCenter, BottomCenter, new Vector2(0f, 40f), new Vector2(320f, 74f), menu.Close, Palette.Cyan, true);
        panel.gameObject.SetActive(false);
        return menu;
    }
}

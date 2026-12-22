using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public static class SupUiFactory
{
    private static Font uiFont;
    private static Sprite buttonThemeSprite;
    private static Sprite barFillSprite;

    public static void SetButtonTheme(Sprite sprite)
    {
        if (sprite != null) buttonThemeSprite = sprite;
    }

    public static Font UiFont
    {
        get
        {
            if (uiFont == null)
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return uiFont;
        }
    }

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referencePixelsPerUnit = 100f;

        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        new GameObject("Mobile EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static Image CreatePanel(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        SetRect(item.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Text CreateLabel(Transform parent, string name, string value, int fontSize,
        Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        SetRect(item.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

        Text label = item.GetComponent<Text>();
        label.font = UiFont;
        label.text = value;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = alignment;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(Transform parent, string name, string value,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
        Color color, UnityAction onClick)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        item.transform.SetParent(parent, false);
        SetRect(item.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

        Image image = item.GetComponent<Image>();
        image.color = buttonThemeSprite != null ? Color.white : color;
        image.raycastTarget = true;
        if (buttonThemeSprite != null)
        {
            image.sprite = buttonThemeSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
        }

        Button button = item.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.65f, 0.9f, 1f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        Color labelColor = buttonThemeSprite != null
            ? new Color(0.14901961f, 0f, 0.3254902f, 1f)
            : Color.white;
        Text label = CreateLabel(item.transform, "Label", value, 50, labelColor,
            TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
            new Vector2(24f, 8f), new Vector2(-24f, -8f));
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 32;
        label.resizeTextMaxSize = 56;
        return button;
    }

    public static Image CreateBar(Transform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        Image background = CreatePanel(parent, name + " Background",
            new Color(0.04f, 0.08f, 0.12f, 0.8f), anchorMin, anchorMax, offsetMin, offsetMax);

        GameObject fillObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(background.transform, false);
        SetRect(fillObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(5f, 5f), new Vector2(-5f, -5f));

        Image fill = fillObject.GetComponent<Image>();
        if (barFillSprite == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            barFillSprite = Sprite.Create(texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        fill.sprite = barFillSprite;
        fill.color = color;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
        return fill;
    }

    public static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }
}

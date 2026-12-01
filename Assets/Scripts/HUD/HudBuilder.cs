using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared colours and helpers for building the cockpit and spectator HUDs in code.</summary>
public static class HudBuilder
{
    public static readonly Color PanelColor = new Color(0.04f, 0.05f, 0.07f, 0.78f);
    public static readonly Color BarBackground = new Color(1f, 1f, 1f, 0.12f);
    public static readonly Color TextColor = new Color(0.96f, 0.96f, 0.96f);
    public static readonly Color LabelColor = new Color(0.65f, 0.68f, 0.72f);
    public static readonly Color Accent = new Color(1f, 0.76f, 0.12f);      // best time
    public static readonly Color BrakeRed = new Color(0.86f, 0.1f, 0.1f);
    public static readonly Color Good = new Color(0.25f, 0.85f, 0.4f);      // new best / throttle
    public static readonly Color Warn = new Color(1f, 0.55f, 0.1f);         // lap not counted

    public static RectTransform CreateRect(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return rect;
    }

    /// <summary>Rect that fills its parent, with optional padding.</summary>
    public static RectTransform CreateFill(string name, Transform parent, float padding = 0f)
    {
        RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-padding * 2f, -padding * 2f));
        return rect;
    }

    public static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI AddText(RectTransform rect, string text, float fontSize, Color color,
        TextAlignmentOptions alignment, bool bold = false)
    {
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    /// <summary>Horizontal bar filled from the left. Set fill with SetFill.</summary>
    public static RectTransform CreateBar(string name, Transform parent, Vector2 anchoredPosition, Vector2 size,
        Color fillColor, out RectTransform fill)
    {
        RectTransform bg = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), anchoredPosition, size);
        AddImage(bg, BarBackground);

        fill = CreateRect("Fill", bg, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        AddImage(fill, fillColor);
        return bg;
    }

    public static void SetFill(RectTransform fill, float amount)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
    }

    /// <summary>m:ss.ff, or dashes when there is no time yet.</summary>
    public static string FormatTime(float seconds, bool dashesWhenZero = false)
    {
        if (dashesWhenZero && seconds <= 0f) return "-:--.--";
        int minutes = (int)(seconds / 60f);
        return $"{minutes}:{seconds - minutes * 60f:00.00}";
    }
}

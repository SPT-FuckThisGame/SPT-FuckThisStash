using System;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>Builds the basic parts of the mod's windows.</summary>
internal static class UiFactory
{
    internal static RectTransform CreateRect(string name, Transform parent)
    {
        var gameObject = new GameObject(name, Il2CppType.Of<RectTransform>()) { layer = parent.gameObject.layer };
        gameObject.transform.SetParent(parent, false);
        return (RectTransform)gameObject.transform;
    }

    /// <summary>Places a rect inside its parent, measured from the top left corner.</summary>
    internal static RectTransform CreateRect(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = CreateRect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    internal static void Stretch(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    internal static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    /// <summary>A filled panel with a one-pixel border.</summary>
    internal static RectTransform AddPanel(RectTransform rect, Color fill)
    {
        AddImage(rect, Palette.Border);
        var inner = CreateRect("Fill", rect);
        Stretch(inner, 1, 1, 1, 1);
        AddImage(inner, fill);
        return inner;
    }

    internal static TextMeshProUGUI AddLabel(RectTransform rect, string text, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    internal static TextButton AddButton(RectTransform rect, string text, Action onClick, float size = 14f)
    {
        var background = AddImage(rect, Color.white);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => onClick());
        var labelRect = CreateRect("Label", rect);
        Stretch(labelRect, 4, 0, 4);
        var label = AddLabel(labelRect, text, size, Palette.Text, TextAlignmentOptions.Midline);
        var result = new TextButton(button, label);
        result.SetSelected(false);
        return result;
    }

    /// <remarks>
    /// The text component has to be assigned before the field is enabled for the first time: only then does TextMeshPro
    /// create its caret. The field is therefore assembled while inactive.
    /// </remarks>
    internal static TMP_InputField AddInput(RectTransform rect, string hint, Action<string> onChanged)
    {
        rect.gameObject.SetActive(false);
        var background = AddImage(rect, Palette.Control);
        var viewport = CreateRect("Text Area", rect);
        Stretch(viewport, 8, 2, 8, 2);
        viewport.gameObject.AddComponent<RectMask2D>();
        var textRect = CreateRect("Text", viewport);
        Stretch(textRect, 2, 0, 2);
        var text = AddLabel(textRect, "", 14f, Palette.Text);
        text.richText = false;
        text.overflowMode = TextOverflowModes.Overflow;
        var hintRect = CreateRect("Hint", viewport);
        Stretch(hintRect, 2, 0, 2);
        var input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = AddLabel(hintRect, hint, 14f, Palette.DimText);
        input.customCaretColor = true;
        input.caretColor = Palette.Text;
        input.onValueChanged.AddListener(value => onChanged(value));
        rect.gameObject.SetActive(true);
        return input;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>A button with a label that can be shown as selected.</summary>
internal sealed class TextButton
{
    private readonly Button _button;
    private readonly TextMeshProUGUI _label;

    internal TextButton(Button button, TextMeshProUGUI label)
    {
        _button = button;
        _label = label;
    }

    internal void SetSelected(bool selected)
    {
        var normal = selected ? Palette.Selected : Palette.Control;
        var colors = _button.colors;
        colors.normalColor = colors.selectedColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Color.white, 0.15f);
        colors.pressedColor = Color.Lerp(normal, Color.black, 0.2f);
        colors.disabledColor = Color.Lerp(normal, Palette.Background, 0.6f);
        colors.fadeDuration = 0.05f;
        _button.colors = colors;
        _label.color = selected ? Palette.DarkText : Palette.Text;
    }

    internal void SetInteractable(bool interactable)
    {
        _button.interactable = interactable;
        _label.alpha = interactable ? 1f : 0.35f;
    }

    internal void SetText(string text) => _label.text = text;
}

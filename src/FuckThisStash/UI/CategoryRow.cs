using System;
using FuckThisStash.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>One reusable line of the category list.</summary>
internal sealed class CategoryRow
{
    internal const float Height = 26f;
    private const float Indent = 18f;
    private const float BoxSize = 16f;

    private readonly RectTransform _rect;
    private readonly RectTransform _shifted;
    private readonly TextMeshProUGUI _arrow;
    private readonly Image _check;
    private readonly TextMeshProUGUI _name;
    private readonly TextMeshProUGUI _count;
    private ListedNode _line;

    /// <param name="onToggled">Called when the box or name is clicked.</param>
    /// <param name="onExpanded">Called when the arrow is clicked.</param>
    internal CategoryRow(Transform parent, Action<ListedNode> onToggled, Action<CategoryNode> onExpanded)
    {
        _rect = UiFactory.CreateRect("Row", parent);
        _rect.anchorMin = new Vector2(0, 1);
        _rect.anchorMax = _rect.pivot = new Vector2(1, 1);
        _rect.sizeDelta = new Vector2(0, Height);
        var background = UiFactory.AddImage(_rect, Color.white);
        var button = _rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = new Color(1, 1, 1, 0);
        colors.highlightedColor = new Color(1, 1, 1, 0.06f);
        colors.pressedColor = new Color(1, 1, 1, 0.12f);
        colors.fadeDuration = 0.03f;
        button.colors = colors;
        button.onClick.AddListener(() => onToggled(_line));

        _shifted = UiFactory.CreateRect("Content", _rect);
        var arrowRect = UiFactory.CreateRect("Arrow", _shifted, 0, 0, 24, Height);
        var arrowBackground = UiFactory.AddImage(arrowRect, Color.clear);
        var arrowButton = arrowRect.gameObject.AddComponent<Button>();
        arrowButton.targetGraphic = arrowBackground;
        arrowButton.transition = Selectable.Transition.None;
        arrowButton.onClick.AddListener(() => onExpanded(_line.Node));
        var arrowLabel = UiFactory.CreateRect("Label", arrowRect);
        UiFactory.Stretch(arrowLabel);
        _arrow = UiFactory.AddLabel(arrowLabel, "", 16f, Palette.Text, TextAlignmentOptions.Midline);

        var box = UiFactory.CreateRect("Box", _shifted, 26, (Height - BoxSize) / 2, BoxSize, BoxSize);
        UiFactory.AddPanel(box, Palette.Background).GetComponent<Image>().raycastTarget = false;
        box.GetComponent<Image>().raycastTarget = false;
        var check = UiFactory.CreateRect("Check", box);
        UiFactory.Stretch(check, 3, 3, 3, 3);
        _check = UiFactory.AddImage(check, Palette.Selected);
        _check.raycastTarget = false;

        var nameRect = UiFactory.CreateRect("Name", _shifted);
        UiFactory.Stretch(nameRect, 48, 0, 60);
        _name = UiFactory.AddLabel(nameRect, "", 14f, Palette.Text);
        var countRect = UiFactory.CreateRect("Count", _rect);
        UiFactory.Stretch(countRect, 0, 0, 10);
        _count = UiFactory.AddLabel(countRect, "", 12f, Palette.DimText, TextAlignmentOptions.MidlineRight);
    }

    internal void Show(ListedNode line, int index, bool isExpandable, bool isExpanded)
    {
        _line = line;
        var node = line.Node;
        var state = line.State;
        _rect.gameObject.SetActive(true);
        _rect.anchoredPosition = new Vector2(0, -index * Height);
        UiFactory.Stretch(_shifted, 4 + line.Depth * Indent);
        _arrow.transform.parent.gameObject.SetActive(isExpandable);
        _arrow.text = isExpanded ? "–" : "+";
        _check.enabled = state != CheckState.Off;
        // A partly allowed category shows a dim bar instead of a full box.
        var inset = state == CheckState.Mixed ? 7f : 3f;
        _check.color = state == CheckState.Mixed ? Palette.Warning : Palette.Selected;
        UiFactory.Stretch(_check.rectTransform, 3, inset, 3, inset);
        _name.text = line.IsPartial ? $"{node.Name}  <color=#{ColorUtility.ToHtmlStringRGB(Palette.DimText)}>(only what is listed)</color>" : node.Name;
        _name.color = state == CheckState.Off ? Palette.DimText : Palette.Text;
        _name.fontStyle = node.IsItem ? FontStyles.Normal : FontStyles.Bold;
        _count.text = node.OwnedCount > 0 ? node.OwnedCount.ToString() : "";
    }

    internal void Hide() => _rect.gameObject.SetActive(false);
}

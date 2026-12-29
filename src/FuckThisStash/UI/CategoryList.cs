using System;
using System.Collections.Generic;
using FuckThisStash.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>The scrollable category tree. Only visible lines exist as objects, because it can have thousands.</summary>
internal sealed class CategoryList
{
    private readonly RectTransform _viewport;
    private readonly RectTransform _content;
    private readonly ScrollRect _scroll;
    private readonly List<CategoryRow> _rows = new();
    private readonly HashSet<CategoryNode> _expanded = new();
    private readonly Action<ListedNode> _onToggled;
    private List<ListedNode> _visible = new();
    private CategoryNode _root;
    private string _search = "";
    private bool _isOwnedOnly;

    internal CategoryList(RectTransform area, Action<ListedNode> onToggled)
    {
        _onToggled = onToggled;
        _viewport = UiFactory.CreateRect("Viewport", area);
        UiFactory.Stretch(_viewport, 0, 0, 10);
        UiFactory.AddImage(_viewport, Color.clear);
        _viewport.gameObject.AddComponent<RectMask2D>();
        _content = UiFactory.CreateRect("Content", _viewport);
        _content.anchorMin = new Vector2(0, 1);
        _content.anchorMax = Vector2.one;
        _content.pivot = new Vector2(0.5f, 1);

        _scroll = area.gameObject.AddComponent<ScrollRect>();
        _scroll.viewport = _viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.inertia = false;
        _scroll.scrollSensitivity = CategoryRow.Height * 3;
        _scroll.verticalScrollbar = CreateScrollbar(area);
        _scroll.onValueChanged.AddListener(_ => ShowRows());
    }

    internal void Show(CategoryNode root)
    {
        _root = root;
        _search = "";
        _isOwnedOnly = false;
        _expanded.Clear();
        _expanded.Add(root);
        Rebuild(resetScroll: true);
    }

    internal void Filter(string search, bool ownedOnly)
    {
        _search = search.Trim();
        _isOwnedOnly = ownedOnly;
        Rebuild(resetScroll: true);
    }

    /// <summary>Redraws the lines after states changed.</summary>
    internal void Refresh() => ShowRows();

    private void Rebuild(bool resetScroll)
    {
        _visible = CategoryFilter.List(_root, _expanded, _search, _isOwnedOnly);
        _content.sizeDelta = new Vector2(0, _visible.Count * CategoryRow.Height);
        if (resetScroll) _content.anchoredPosition = Vector2.zero;
        ShowRows();
    }

    private void ShowRows()
    {
        var first = Mathf.Max(0, Mathf.FloorToInt(_content.anchoredPosition.y / CategoryRow.Height));
        var count = Mathf.Min(_visible.Count - first, Mathf.CeilToInt(_viewport.rect.height / CategoryRow.Height) + 1);
        while (_rows.Count < count) _rows.Add(new CategoryRow(_content, line => _onToggled(line), ToggleExpanded));
        for (var i = 0; i < _rows.Count; i++)
        {
            if (i >= count)
            {
                _rows[i].Hide();
                continue;
            }

            var line = _visible[first + i];
            var node = line.Node;
            _rows[i].Show(line, first + i, node.Children.Count > 0 && node != _root && _search.Length == 0, _expanded.Contains(node));
        }
    }

    private void ToggleExpanded(CategoryNode node)
    {
        if (!_expanded.Remove(node)) _expanded.Add(node);
        Rebuild(resetScroll: false);
    }

    private static Scrollbar CreateScrollbar(RectTransform area)
    {
        var track = UiFactory.CreateRect("Scrollbar", area);
        track.anchorMin = new Vector2(1, 0);
        track.anchorMax = track.pivot = Vector2.one;
        track.sizeDelta = new Vector2(8, 0);
        UiFactory.AddImage(track, Palette.Background);
        var handle = UiFactory.CreateRect("Handle", track);
        UiFactory.Stretch(handle);
        var image = UiFactory.AddImage(handle, Palette.Border);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.targetGraphic = image;
        scrollbar.handleRect = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        return scrollbar;
    }
}

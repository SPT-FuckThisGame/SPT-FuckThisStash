using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using FuckThisStash.Tiles;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>Shows on a container's tile how full the container is. Item tiles are reused, so it follows whatever item its tile shows.</summary>
/// <remarks>
/// The game reports every change inside a container to all containers around it, so the cells are only counted then.
/// The position is checked regularly instead: names, tags and icons on a tile are changed by the game and other mods at
/// any time, without notice.
/// </remarks>
internal sealed class CapacityCounter : MonoBehaviour
{
    private const float LayoutInterval = 0.25f;
    private const float FontSize = 10f;
    private const float PlatePadding = 3f;

    /// <summary>The counters on tiles that are shown at the moment.</summary>
    private static readonly List<CapacityCounter> Active = new();
    private static readonly Il2CppSystem.Collections.Generic.List<Graphic> Graphics = new();
    private static readonly List<TileRect> Obstacles = new();

    /// <summary>An array of the game, because it can't write into a managed one.</summary>
    private static readonly Il2CppStructArray<Vector3> Corners = new(4);

    private GridItemView _view;
    private RectTransform _rect;
    private Image _plate;
    private TextMeshProUGUI _label;
    private CompoundItem _container;
    private CompoundItem _watched;
    private Capacity _capacity;
    private Action<Item> _onChildrenChanged;
    private bool _isInFlea;
    private bool _isCountDue;
    private float _nextLayout;
    private float _textWidth;

    public CapacityCounter(IntPtr pointer)
        : base(pointer)
    {
    }

    /// <summary>Called for every tile that gets an item.</summary>
    internal static void Bind(GridItemView view, Item item, ItemController controller, IItemOwner owner)
    {
        // Traders, offers, rewards and bodies use the same tiles, but only what the player owns gets a counter.
        var container = Containers.HasGrids(item) && controller is InventoryController && owner?.Pointer == controller.Pointer && owner.OwnerType == EOwnerType.Profile
            ? (CompoundItem)item
            : null;
        var counter = view.GetComponent<CapacityCounter>();
        if (counter == null)
        {
            // Most items are no containers, so tiles only get a counter once they need one.
            if (container == null || view.ItemInscription == null) return;
            counter = view.gameObject.AddComponent<CapacityCounter>();
            counter.Create(view);
        }

        counter._container = container;
        counter._isInFlea = view.ItemContext is { ViewType: EItemViewType.Ragfair or EItemViewType.NewOffer };
        counter.Watch(counter.isActiveAndEnabled ? container : null);
        counter.Invalidate();
    }

    /// <summary>Called every frame. Each counter only does something a few times per second.</summary>
    internal static void UpdateAll()
    {
        if (Active.Count == 0) return;
        var now = Time.unscaledTime;
        foreach (var counter in Active)
        {
            if (now >= counter._nextLayout) counter.UpdateLayout(now);
        }
    }

    private void Create(GridItemView view)
    {
        _view = view;
        _onChildrenChanged = OnChildrenChanged;
        _rect = UiFactory.CreateRect("FuckThisStash Counter", transform);
        _plate = UiFactory.AddImage(_rect, new Color(0f, 0f, 0f, 0.65f));
        _plate.raycastTarget = false;
        var labelRect = UiFactory.CreateRect("Label", _rect);
        UiFactory.Stretch(labelRect);
        _label = UiFactory.AddLabel(labelRect, "", FontSize, Color.white);
        _label.font = view.ItemInscription.font;
        _label.enableAutoSizing = true;
        _label.fontSizeMin = 7f;
        _label.fontSizeMax = FontSize;
        _label.overflowMode = TextOverflowModes.Truncate;
        _label.richText = false;
    }

    private void OnEnable()
    {
        Active.Add(this);
        Settings.Changed += Invalidate;
        Watch(_container);
        Invalidate();
    }

    private void OnDisable()
    {
        Active.Remove(this);
        Settings.Changed -= Invalidate;
        Watch(null);
    }

    private void UpdateLayout(float now)
    {
        _nextLayout = now + LayoutInterval;
        var isShown = TileLayout.ShowsCounter && _container != null && _view.Item == _container && _view.IsSearched && !Containers.IsFolded(_container) && IsWantedHere();
        if (isShown && _isCountDue) Count();
        // While the count is not up to date it stays due, so that it is made up for once the counter is shown again.
        _label.enabled = isShown && Place();
        // In the middle the number lies on the picture of the item, which can have any color.
        _plate.enabled = _label.enabled && TileLayout.IsCounterUnderMarker;
        if (!isShown) return;

        // The game hides all children of a tile whose item is not searched yet, and later only shows its own again.
        if (!_rect.gameObject.activeSelf) _rect.gameObject.SetActive(true);
        _rect.SetAsLastSibling();
    }

    private bool IsWantedHere()
    {
        if (_isInFlea) return Settings.ShowCapacityInFlea.Value;
        return Settings.ShowCapacityOnCharacter.Value || !Containers.IsOnCharacter(_container);
    }

    private void Watch(CompoundItem container)
    {
        if (_watched != null) _watched.ChildrenChanged._onChange -= _onChildrenChanged;
        _watched = container;
        if (_watched != null) _watched.ChildrenChanged._onChange += _onChildrenChanged;
    }

    private void OnChildrenChanged(Item child)
    {
        _isCountDue = true;
        _nextLayout = 0f;
    }

    private void Invalidate()
    {
        _isCountDue = true;
        _nextLayout = 0f;
        _capacity = default;
    }

    private void Count()
    {
        _isCountDue = false;
        var capacity = CapacityReader.Measure(_container, Settings.CountNestedContainers.Value);
        if (capacity.Equals(_capacity)) return;
        _capacity = capacity;
        _label.text = $"{(Settings.CapacityDisplay.Value == CapacityDisplay.Used ? capacity.Used : capacity.Available)}/{capacity.Total}";
        _textWidth = _label.GetPreferredValues(_label.text).x + 1f;
        // Green when empty, yellow at half, red when full.
        _label.color = Settings.ColorCapacity.Value
            ? new Color(Mathf.Min(1f, capacity.Fullness * 2f), Mathf.Min(1f, 2f - capacity.Fullness * 2f), 0f)
            : Color.white;
    }

    #region Position

    private bool Place()
    {
        if (TileLayout.IsCounterUnderMarker)
        {
            var cells = _container.CalculateCellSize();
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 1f);
            _rect.sizeDelta = new Vector2(Mathf.Min(_textWidth + 2f * PlatePadding, _view.RectTransform.rect.width - 2f * CounterPlacement.Inset), TileLayout.CenteredLabelHeight);
            _rect.anchoredPosition = new Vector2(0f, -TileLayout.MarkerShift(cells) - TileLayout.MarkerSize(cells) / 2f);
            _label.alignment = TextAlignmentOptions.Midline;
            return true;
        }

        var tile = _view.RectTransform.rect;
        CollectObstacles(tile);
        var isRight = Settings.CapacityPosition.Value == CounterPosition.TopRight;
        if (!CounterPlacement.TryPlace(tile.width, tile.height, _textWidth, isRight, Obstacles, out var placement)) return false;
        _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(isRight ? 1f : 0f, 1f);
        _rect.sizeDelta = new Vector2(placement.Width, placement.Height);
        _rect.anchoredPosition = new Vector2(isRight ? -CounterPlacement.Inset : CounterPlacement.Inset, -placement.Top);
        _label.alignment = isRight ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
        return true;
    }

    private void CollectObstacles(Rect tile)
    {
        Obstacles.Clear();
        _view.GetComponentsInChildren(false, Graphics);
        for (var i = 0; i < Graphics.Count; i++)
        {
            var graphic = Graphics[i];
            // The bounds of a text already include characters drawn with a fallback font.
            if (graphic == _label || graphic == _plate || graphic is TMP_SubMeshUI || !IsVisible(graphic)) continue;
            var isTag = graphic == _view._tagColor;
            if (isTag && (_view.TagName == null || string.IsNullOrWhiteSpace(_view.TagName.text))) continue;
            if (graphic is TMP_Text text)
            {
                if (!string.IsNullOrWhiteSpace(text.text)) Obstacles.Add(BoundsOf(text, tile));
                continue;
            }

            if (graphic is Text legacy && string.IsNullOrWhiteSpace(legacy.text)) continue;
            graphic.rectTransform.GetWorldCorners(Corners);
            var bounds = ToTile(tile);
            // Large graphics are the background and the item's picture. Texts and tags always count.
            if (!isTag && graphic is not Text && bounds.Width > tile.width * 0.5f && bounds.Height > tile.height * 0.5f) continue;
            Obstacles.Add(bounds);
        }

        Graphics.Clear();
    }

    /// <summary>The space the characters take, because the rect of a text may cover the whole tile.</summary>
    private TileRect BoundsOf(TMP_Text text, Rect tile)
    {
        // A text that was changed since it was last drawn still has its old bounds.
        if (text.havePropertiesChanged) text.ForceMeshUpdate();
        var bounds = text.textBounds;
        if (bounds.size.x <= 0f || bounds.size.y <= 0f)
        {
            text.rectTransform.GetWorldCorners(Corners);
            return ToTile(tile);
        }

        var min = bounds.min;
        var max = bounds.max;
        Corners[0] = text.transform.TransformPoint(new Vector3(min.x, min.y));
        Corners[1] = text.transform.TransformPoint(new Vector3(min.x, max.y));
        Corners[2] = text.transform.TransformPoint(new Vector3(max.x, max.y));
        Corners[3] = text.transform.TransformPoint(new Vector3(max.x, min.y));
        return ToTile(tile);
    }

    /// <summary>Converts <see cref="Corners"/> from world space.</summary>
    private TileRect ToTile(Rect tile)
    {
        var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (var i = 0; i < Corners.Length; i++)
        {
            Vector2 local = _view.RectTransform.InverseTransformPoint(Corners[i]);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        return new TileRect(min.x - tile.xMin, tile.yMax - max.y, max.x - min.x, max.y - min.y);
    }

    private static bool IsVisible(Graphic graphic)
    {
        return graphic.isActiveAndEnabled && graphic.color.a > 0f && graphic.canvasRenderer.GetAlpha() > 0f && !graphic.canvasRenderer.cull;
    }

    #endregion
}

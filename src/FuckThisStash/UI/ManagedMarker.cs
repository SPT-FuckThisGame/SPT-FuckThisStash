using System;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using FuckThisStash.Rules;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>The cogwheel on managed containers. Item tiles are reused, so it follows whatever item its tile shows.</summary>
internal sealed class ManagedMarker : MonoBehaviour
{
    private MarkerGraphic _graphic;
    private string _itemId;
    private IntVec2 _cells;
    private string _profileId;

    public ManagedMarker(IntPtr pointer)
        : base(pointer)
    {
    }

    /// <summary>Called for every tile that gets an item.</summary>
    internal static void Bind(GridItemView view, Item item, ItemController controller)
    {
        var marker = view.GetComponent<ManagedMarker>();
        if (marker == null)
        {
            // Most items are no containers, so tiles only get a marker once they need one.
            if (!Containers.HasGrids(item) || controller is not InventoryController) return;
            marker = view.gameObject.AddComponent<ManagedMarker>();
        }

        marker._itemId = item.Id;
        marker._cells = item.CalculateCellSize();
        marker._profileId = (controller as InventoryController)?.Profile?.ProfileId;
        marker.Refresh();
    }

    private void OnEnable()
    {
        RuleStore.Changed += Refresh;
        StashActions.Organized += Refresh;
        Settings.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        RuleStore.Changed -= Refresh;
        StashActions.Organized -= Refresh;
        Settings.Changed -= Refresh;
    }

    private void CreateGraphic()
    {
        var rect = UiFactory.CreateRect("FuckThisStash Marker", transform);
        UiFactory.Stretch(rect);
        _graphic = rect.gameObject.AddComponent<MarkerGraphic>();
        _graphic.raycastTarget = false;
    }

    private void Refresh()
    {
        var rule = Settings.ShowMarker.Value && _profileId != null && _itemId != null ? RuleStore.For(_profileId).FindEnabled(_itemId) : null;
        if (_graphic != null) _graphic.enabled = rule != null;
        if (rule == null) return;
        if (_graphic == null) CreateGraphic();
        var color = Palette.Of(rule.Priority);
        color.a = Settings.MarkerOpacity.Value;
        _graphic.Show(color, TileLayout.MarkerSize(_cells), TileLayout.MarkerShift(_cells), StashActions.HasUnresolvedItems(_itemId));
        _graphic.transform.SetAsLastSibling();
    }
}

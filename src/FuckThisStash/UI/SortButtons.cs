using System;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>Adds the right-click menu and a tooltip to a sort button and, in the stash, the buttons for Unload and Organize above it.</summary>
internal sealed class SortButtons : MonoBehaviour, IPointerClickHandler
{
    private InventoryController _controller;
    private CompoundItem _container;
    private ActionButton[] _actions = Array.Empty<ActionButton>();
    private HoverTooltipArea _tooltip;

    public SortButtons(IntPtr pointer)
        : base(pointer)
    {
    }

    internal static void Attach(GridSortPanel panel, InventoryController controller, CompoundItem container)
    {
        var isSupported = controller is BackEndInventoryController;
        var buttons = panel.GetComponent<SortButtons>();
        if (buttons == null)
        {
            if (!isSupported) return;
            // Copied before the menu and tooltip are added, because a copy would bring its own.
            var actions = CreateActions(panel);
            buttons = panel.gameObject.AddComponent<SortButtons>();
            buttons._actions = actions;
            buttons._tooltip = panel.gameObject.AddComponent<HoverTooltipArea>();
        }

        buttons._controller = isSupported ? controller : null;
        buttons._container = container;
        buttons._tooltip.enabled = isSupported;
        buttons._tooltip.SetMessageText(container is Stash
            ? "Sort: sorts the stash. Right-click to sort by value or weight."
            : "Sort: sorts this container. Right-click to sort by value or weight, or to manage the container.", rawText: true);
        foreach (var action in buttons._actions) action.Bind(controller, isSupported && container == controller.Inventory.Stash);
    }

    /// <summary>Runs Unload as if its button was clicked. Does nothing while no stash is shown or a text is being typed.</summary>
    internal static void PressUnload()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected != null && selected.GetComponent<TMP_InputField>() != null) return;
        foreach (var button in FindObjectsOfType<ActionButton>())
        {
            if (button.IsUnload) button.Press();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right && _controller != null) StashMenu.OpenForSort(_controller, _container, eventData.position);
    }

    private static ActionButton[] CreateActions(GridSortPanel panel)
    {
        // Only the stash screens stack their buttons in a layout group; elsewhere there is no room for more.
        if (panel.transform.parent.GetComponent<VerticalLayoutGroup>() == null) return Array.Empty<ActionButton>();
        if (panel.GetComponentInParent<TraderDealScreen>(includeInactive: true) != null) return Array.Empty<ActionButton>();
        return new[]
        {
            ActionButton.Create(panel, "Unload", Icons.Unload, isUnload: true, StashActions.UnloadAsync, openMenu: null,
                "Unload: moves the loot found in raid from your pockets, rig, backpack and secure container to managed containers and the stash."),
            ActionButton.Create(panel, "Organize", Icons.Gear, isUnload: false, StashActions.OrganizeAsync, StashMenu.OpenForOrganize,
                "Organize: sorts the stash and fills all managed containers. Right-click to flatten guns, unload ammo or manage all containers at once.")
        };
    }
}

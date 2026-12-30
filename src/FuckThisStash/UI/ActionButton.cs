using System;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FuckThisStash.UI;

/// <summary>A button of the mod next to the game's sort button, made from a copy of it.</summary>
internal sealed class ActionButton : MonoBehaviour, IPointerClickHandler
{
    private Button _button;
    private InventoryController _controller;
    private Func<InventoryController, Task> _action;
    private Action<InventoryController, Vector2> _openMenu;

    public ActionButton(IntPtr pointer)
        : base(pointer)
    {
    }

    internal bool IsUnload { get; private set; }

    /// <param name="action">Has to handle and report its own failures.</param>
    /// <param name="openMenu">Opens the right-click menu; null for a button without one.</param>
    internal static ActionButton Create(GridSortPanel panel, string name, Sprite icon, bool isUnload, Func<InventoryController, Task> action,
        Action<InventoryController, Vector2> openMenu, string tooltip)
    {
        var copy = Instantiate(panel.gameObject, panel.transform.parent, false);
        copy.name = "FuckThisStash " + name;
        copy.transform.SetSiblingIndex(panel.transform.GetSiblingIndex());
        DestroyImmediate(copy.GetComponent<GridSortPanel>());
        var image = copy.transform.Find("Image").GetComponent<Image>();
        image.sprite = icon;
        image.rectTransform.sizeDelta = new Vector2(20, 20);

        var result = copy.AddComponent<ActionButton>();
        result.IsUnload = isUnload;
        result._action = action;
        result._openMenu = openMenu;
        copy.AddComponent<HoverTooltipArea>().SetMessageText(tooltip, rawText: true);
        result._button = copy.GetComponent<Button>();
        // The copied button would still call the sort handler of the original panel.
        result._button.onClick = new Button.ButtonClickedEvent();
        result._button.onClick.AddListener(result.Press);
        return result;
    }

    internal void Bind(InventoryController controller, bool isShown)
    {
        _controller = controller;
        gameObject.SetActive(isShown);
    }

    internal async void Press()
    {
        EventSystem.current.SetSelectedGameObject(null);
        if (StashActions.IsRunning) return;
        _button.interactable = false;
        await _action(_controller);
        if (_button != null) _button.interactable = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right) _openMenu?.Invoke(_controller, eventData.position);
    }
}

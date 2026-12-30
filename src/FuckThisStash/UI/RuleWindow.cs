using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.UI;
using FuckThisStash.Inventory;
using FuckThisStash.Planning;
using FuckThisStash.Rules;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>The window in which the user decides what a container takes.</summary>
/// <remarks>There is one window, which is never collected because of its base, so it only refers to a container while it is open.</remarks>
internal sealed class RuleWindow : UIInputNode
{
    private const float Width = 1000f;
    private const float WindowHeight = 720f;
    private const float Margin = 16f;
    private const float LeftWidth = 340f;
    private const float RowGap = 62f;

    /// <summary>
    /// What the streamer case still takes on SPT 5.0 although Collector no longer asks for it: Golden rooster figurine, Old firesteel, Armband (Evasion), Can of sprats, Jar of DevilDog mayo, Kotton beanie. The case
    /// is too small for everything, so these start unticked.
    /// </summary>
    private static readonly string[] RetiredCollectorItems =
    {
        "5bc9bc53d4351e00367fbcee",
        "5bc9c377d4351e3bac12251b",
        "60b0f988c4449e4cb624c1da",
        "5bc9c29cd4351e003562b8a3",
        "5bc9b156d4351e00367fbce9",
        "5bd073c986f7747f627e796c"
    };

    private static RuleWindow _instance;
    private static ContainerRule _clipboard;

    private CompoundItem _container;
    private CompoundItem _stash;
    private RuleStore _store;
    private RuleEditor _editor;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _summary;
    private TMP_InputField _search;
    private TextButton _ownedOnlyButton;
    private TextButton _pasteButton;
    private ChoiceRow<bool> _enabled;
    private ChoiceRow<bool> _whenLocked;
    private ChoiceRow<ContainerPriority> _priority;
    private ChoiceRow<FirFilter> _fir;
    private ChoiceRow<NestedContainers> _nested;
    private CategoryList _categories;
    private bool _isOwnedOnly;

    public RuleWindow(IntPtr pointer)
        : base(pointer)
    {
    }

    /// <summary>Opens the window for a container of the player.</summary>
    internal static void Open(InventoryController controller, CompoundItem container)
    {
        var context = ItemUiContext.Instance;
        if (_instance == null)
        {
            var rect = UiFactory.CreateRect("FuckThisStash Rules", context.transform);
            rect.gameObject.SetActive(false);
            _instance = rect.gameObject.AddComponent<RuleWindow>();
            _instance.CreateContent(rect);
        }

        // Tooltips and the context menu come later in the hierarchy and have to stay on top.
        _instance.transform.SetSiblingIndex(context.ContextMenuArea.GetSiblingIndex());
        context.Add(_instance);
        _instance.Show(controller, container);
    }

    internal static void CloseIfOpen()
    {
        if (_instance != null && _instance.gameObject.activeSelf) _instance.Close();
    }

    public override void Close()
    {
        ItemUiContext.Instance.Remove(this);
        base.Close();
        _container = null;
        _stash = null;
        _store = null;
        _editor = null;
    }

    public override ETranslateResult TranslateCommand(ECommand command)
    {
        if (command == ECommand.Escape) Close();
        // The window is modal, and letters typed into the search must not trigger the game's hotkeys.
        return command is ECommand.MakeScreenshot or ECommand.ShowConsole ? ETranslateResult.Ignore : ETranslateResult.Block;
    }

    public override void TranslateAxes(ref Il2CppStructArray<float> axes)
    {
        axes = null;
    }

    public override ECursorResult ShouldLockCursor() => ECursorResult.ShowCursor;

    #region Building

    private void CreateContent(RectTransform rect)
    {
        UiFactory.Stretch(rect);
        UiFactory.AddImage(rect, new Color(0, 0, 0, 0.6f));
        var window = UiFactory.CreateRect("Window", rect);
        window.sizeDelta = new Vector2(Width, WindowHeight);
        var fill = UiFactory.AddPanel(window, Palette.Background);

        _title = UiFactory.AddLabel(UiFactory.CreateRect("Title", fill, Margin, 10, Width - 90, 30), "", 18f, Palette.Text);
        UiFactory.AddButton(UiFactory.CreateRect("Close", fill, Width - 44, 10, 30, 26), "X", Close);
        CreateOptions(fill);
        CreateCategories(fill);
        const float buttonsTop = WindowHeight - 46;
        UiFactory.AddButton(UiFactory.CreateRect("Save", fill, Width - Margin - 130, buttonsTop, 130, 32), "Save", Save).SetSelected(true);
        UiFactory.AddButton(UiFactory.CreateRect("Cancel", fill, Width - Margin - 270, buttonsTop, 130, 32), "Cancel", Close);
    }

    private void CreateOptions(RectTransform parent)
    {
        var y = 54f;
        _enabled = AddChoice(parent, ref y, "Managed by Organize", new[] { (false, "No"), (true, "Yes") }, value => _editor.Rule.Enabled = value);
        _whenLocked = AddChoice(parent, ref y, "Manage when locked, like a pinned one", new[] { (false, "No"), (true, "Yes") },
            value => _editor.Rule.ManageWhenLocked = value);
        _priority = AddChoice(parent, ref y, "Priority: who gets an item that several accept",
            new[] { (ContainerPriority.Low, "Low"), (ContainerPriority.Medium, "Medium"), (ContainerPriority.High, "High") },
            value => _editor.Rule.Priority = value);
        _fir = AddChoice(parent, ref y, "Found in raid", new[] { (FirFilter.Any, "Any"), (FirFilter.OnlyFir, "Only FiR"), (FirFilter.OnlyNonFir, "Only non-FiR") },
            value => _editor.Rule.Fir = value);
        _nested = AddChoice(parent, ref y, "Containers inside this one",
            new[] { (NestedContainers.Keep, "Keep"), (NestedContainers.Allow, "Allow"), (NestedContainers.Deny, "Deny") },
            value => _editor.Rule.Containers = value);
        var help = UiFactory.AddLabel(UiFactory.CreateRect("Help", parent, Margin, y - 4, LeftWidth, 72),
            "Keep: those inside stay, none are added.\nAllow: treated like any other item.\nDeny: those inside are moved out.", 13f, Palette.DimText, TextAlignmentOptions.TopLeft);
        help.enableWordWrapping = true;
        y += 78f;

        _summary = UiFactory.AddLabel(UiFactory.CreateRect("Summary", parent, Margin, y, LeftWidth, 140), "", 14f, Palette.Text, TextAlignmentOptions.TopLeft);
        _summary.enableWordWrapping = true;

        const float half = (LeftWidth - 6) / 2;
        const float copyTop = WindowHeight - 128;
        UiFactory.AddButton(UiFactory.CreateRect("Copy", parent, Margin, copyTop, half, 30), "Copy rules", Copy);
        _pasteButton = UiFactory.AddButton(UiFactory.CreateRect("Paste", parent, Margin + half + 6, copyTop, half, 30), "Paste rules", Paste);
        UiFactory.AddButton(UiFactory.CreateRect("Same", parent, Margin, copyTop + 36, LeftWidth, 30), "Save for all containers of this type", SaveForType);
    }

    private ChoiceRow<T> AddChoice<T>(RectTransform parent, ref float y, string caption, (T, string)[] choices, Action<T> apply)
    {
        UiFactory.AddLabel(UiFactory.CreateRect(caption, parent, Margin, y, LeftWidth, 22), caption, 13f, Palette.DimText);
        var row = new ChoiceRow<T>(parent, Margin, y + 23, LeftWidth, choices, value =>
        {
            apply(value);
            ShowRule();
        });
        y += RowGap;
        return row;
    }

    private void CreateCategories(RectTransform parent)
    {
        const float left = Margin + LeftWidth + 20;
        const float width = Width - left - Margin;
        _search = UiFactory.AddInput(UiFactory.CreateRect("Search", parent, left, 54, width - 136, 30), "Search items and categories", _ => ApplyFilter());
        _ownedOnlyButton = UiFactory.AddButton(UiFactory.CreateRect("Owned", parent, left + width - 130, 54, 130, 30), "Only owned", () =>
        {
            _isOwnedOnly = !_isOwnedOnly;
            ApplyFilter();
        }, 13f);
        var panel = UiFactory.AddPanel(UiFactory.CreateRect("Categories", parent, left, 92, width, WindowHeight - 92 - 60), Palette.Panel);
        _categories = new CategoryList(panel, line =>
        {
            _editor.Toggle(line);
            ShowRule();
        });
    }

    #endregion

    #region Behavior

    private void Show(InventoryController controller, CompoundItem container)
    {
        _container = container;
        _stash = controller.Inventory.Stash;
        _store = RuleStore.For(controller.Profile.ProfileId);
        var rule = _store.Find(container.Id)?.Clone() ?? CreateRule(container);
        // Opening the window for an unmanaged container is a request to manage it.
        rule.Enabled = true;
        var owned = controller.Inventory.Stash.GetAllItems().GroupBy(item => item.StringTemplateId).ToDictionary(group => group.Key, group => group.Count());
        var root = CategoryTree.Build(container, owned);
        _editor = new RuleEditor(root, rule);

        var tag = container.GetItemComponent<TagComponent>()?.Name;
        _title.text = "Manage container: " + container.Name.Localized() + (string.IsNullOrEmpty(tag) ? "" : " (" + tag + ")");
        _isOwnedOnly = false;
        _search.SetTextWithoutNotify("");
        _ownedOnlyButton.SetSelected(false);
        Display();
        Canvas.ForceUpdateCanvases();
        _categories.Show(root);
        ShowRule();
    }

    private static ContainerRule CreateRule(CompoundItem container)
    {
        var rule = new ContainerRule();
        if (!Containers.HoldsOneOfEach(container)) return rule;
        foreach (var id in RetiredCollectorItems) rule.Items[id] = false;
        return rule;
    }

    private void ShowRule()
    {
        var rule = _editor.Rule;
        _enabled.Show(rule.Enabled);
        _whenLocked.Show(rule.ManageWhenLocked);
        _priority.Show(rule.Priority);
        // The streamer case always takes found-in-raid items only.
        _fir.Show(Containers.HoldsOneOfEach(_container) ? FirFilter.OnlyFir : rule.Fir);
        _nested.Show(rule.Containers);
        _pasteButton.SetInteractable(_clipboard != null);
        _categories.Refresh();
        ShowSummary(rule);
    }

    private void ShowSummary(ContainerRule rule)
    {
        var total = 0;
        var used = 0;
        var mismatches = 0;
        var isSet = Containers.HoldsOneOfEach(_container);
        var present = new HashSet<string>();
        foreach (var grid in _container.Grids)
        {
            total += grid.GridWidth * grid.GridHeight;
            foreach (var item in grid.Items)
            {
                var size = item.CalculateCellSize();
                used += size.X * size.Y;
                if (!Fits(rule, item, isSet) || (isSet && !present.Add(item.StringTemplateId))) mismatches++;
            }
        }

        _summary.text = $"{used} of {total} cells used." + (isSet ? "\nTakes exactly one of each item for the quest Collector, found in raid only, before all other containers." : "") + (rule.Enabled && mismatches > 0
            ? $"\n<color=#{ColorUtility.ToHtmlStringRGB(Palette.Warning)}>{mismatches} items inside don't match these rules. Organize moves them elsewhere if there is room.</color>"
            : "");
    }

    private static bool Fits(ContainerRule rule, Item item, bool isSet)
    {
        if (!isSet && Containers.HasGrids(item) && rule.Containers != NestedContainers.Allow) return rule.Containers == NestedContainers.Keep;
        var fir = isSet ? FirFilter.OnlyFir : rule.Fir;
        if (fir == FirFilter.OnlyFir && !item.SpawnedInSession || fir == FirFilter.OnlyNonFir && item.SpawnedInSession) return false;
        return rule.Allows(item.StringTemplateId, ItemCategories.PathOf(item.StringTemplateId));
    }

    private void ApplyFilter()
    {
        _ownedOnlyButton.SetSelected(_isOwnedOnly);
        _categories.Filter(_search.text, _isOwnedOnly);
    }

    private void Copy()
    {
        _clipboard = _editor.Rule.Clone();
        ShowRule();
    }

    private void Paste()
    {
        _editor.Replace(_clipboard.Clone());
        ShowRule();
    }

    private void Save()
    {
        _store.Set(_container.Id, _editor.Rule);
        Close();
    }

    private void SaveForType()
    {
        _store.Set(_stash.GetAllItems().Where(item => item.StringTemplateId == _container.StringTemplateId)
            .Select(item => new KeyValuePair<string, ContainerRule>(item.Id, _editor.Rule.Clone())));
        Close();
    }

    #endregion
}

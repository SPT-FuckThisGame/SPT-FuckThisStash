using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using JsonType;
using AbstractOperation = EFT.InventoryLogic.Operations.AbstractOperation;

namespace FuckThisStash.Inventory;

/// <summary>
/// The game's sort request with two differences: targets can be slots as well as grids, and the game's inventory-wide
/// listeners hear of it once instead of once per item.
/// </summary>
/// <remarks>
/// Quests, the hideout and the weight display listen to every completed add and remove and need about 15 ms per
/// moved item together. They track what the inventory holds, which moves within the stash don't change. Grid views
/// still get every event.
/// </remarks>
internal sealed class BatchMoveOperation : AbstractOperation
{
    private readonly IReadOnlyList<PlannedMove> _moves;
    private readonly InventoryController _controller;
    private readonly List<ContainerRemoveResult> _removed = new();
    private readonly List<ContainerAddResult> _added = new();

    /// <summary>What every item was in before the moves: the stash or the character's equipment.</summary>
    private Item[] _originRoots;

    internal BatchMoveOperation(InventoryController controller, IReadOnlyList<PlannedMove> moves)
        : base(controller.GetAndIncrementNextOperationId(), controller)
    {
        _controller = controller;
        _moves = moves;
    }

    /// <summary>True while the events of a batch are raised and the inventory-wide listeners must not run.</summary>
    internal static bool HoldsListeners { get; private set; }

    public override void ExecuteInternal(Callback callback)
    {
        // Afterwards it is too late: a worn backpack may have moved to the stash together with the item that was in it.
        _originRoots = _moves.Select(move => RootOf(move.Item.CurrentAddress)).ToArray();
        var error = LayoutApplier.Perform(_moves, _removed, _added);
        if (error != null)
        {
            LayoutApplier.TakeBack(_removed, _added);
            callback(new FailedResult(error.ToString()));
            return;
        }

        foreach (var removal in _removed) MarkGunAsChanged(removal.Address);
        foreach (var addition in _added) MarkGunAsChanged(addition.Address);
        callback(SuccessfulResult.New);
    }

    public override BaseInventoryCommand ToBaseInventoryCommand(string ownerId)
    {
        return new ApplyInventoryChangesOperation.ApplyInventoryChangesCommand
        {
            ChangedItems = _moves.Select(move => new FlatItem
            {
                _id = move.Item.Id,
                _tpl = move.Item.TemplateId,
                parentId = move.To.Container.ParentItem.Id,
                slotId = move.To.Container.ID,
                location = move.To is GridItemAddress address ? ItemDeserializer.SaveItemLocation(address.LocationInGrid) : null
            }).ToArray()
        };
    }

    public override InventoryOperationDescriptor ToDescriptor() => throw new ClientBackendOnlyOperationException(this);

    /// <summary>Called by the game once the operation is done, to raise the events.</summary>
    public override void Dispose()
    {
        if (Status != EOperationStatus.Succeeded || _added.Count == 0) return;

        // Items that come from the character change what it wears and carries, so for them everybody has to be told.
        var isWithinStash = _added.Select((addition, i) => RootOf(addition.Address) == _originRoots[i]).ToArray();
        try
        {
            for (var i = 0; i < _removed.Count; i++) RaiseBoth(_removed[i], isWithinStash[i]);
            for (var i = 0; i < _added.Count; i++) RaiseBoth(_added[i], isWithinStash[i]);
        }
        finally
        {
            HoldsListeners = false;
        }

        if (!isWithinStash[isWithinStash.Length - 1]) return;
        var from = _removed[_removed.Count - 1];
        var to = _added[_added.Count - 1];
        _controller.SafeRemoveItemEvent(new RemoveItemEventArgs(from.Item, from.Address, CommandStatus.Succeed, _controller));
        _controller.SafeAddItemEventInvoke(new AddItemEventArgs(to.Item, to.Address, CommandStatus.Succeed, _controller));
    }

    private void RaiseBoth(ItemInContainerOperationResult result, bool holdsListeners)
    {
        HoldsListeners = holdsListeners;
        result.RaiseEvents(_controller, CommandStatus.Begin);
        result.RaiseEvents(_controller, CommandStatus.Succeed);
    }

    /// <summary>The outermost item around an address. The game's <c>GetRootItem</c> stops at the first container with a grid.</summary>
    private static Item RootOf(ItemAddress address)
    {
        var parent = address.Container.ParentItem;
        return parent.GetAllParentItems().LastOrDefault() ?? parent;
    }

    /// <summary>The game does the same after every change to the parts of a gun and the rounds in it.</summary>
    private static void MarkGunAsChanged(ItemAddress address)
    {
        if (address is GridItemAddress) return;
        var holder = address.Container.ParentItem;
        var gun = holder as Weapon ?? holder.GetAllParentItems(onlyMerged: true).OfType<Weapon>().FirstOrDefault();
        if (gun != null) ItemManipulator.ChangeVersion(gun, simulate: false);
    }
}

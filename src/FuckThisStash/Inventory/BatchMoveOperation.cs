using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using Il2CppInterop.Runtime.Injection;
using JsonType;
using SPTushonka.Reflection.Il2Cpp;
using AbstractOperation = EFT.InventoryLogic.Operations.AbstractOperation;

namespace FuckThisStash.Inventory;

/// <summary>
/// The game's sort request with two differences: targets can be slots as well as grids, and the game's inventory-wide
/// listeners hear of it once instead of once per item.
/// </summary>
/// <remarks>
/// Quests, the hideout and the weight display listen to every completed add and remove and need about 15 ms per
/// moved item together (measured on SPT 4.1). They track what the inventory holds, which moves within the stash don't
/// change. Grid views still get every event.
/// <para>
/// The game calls the overrides from native code. An exception that leaves one of them is logged and replaced by an
/// empty result, so each one deals with its own failures. Objects of this class are never collected, because its base
/// is neither a component nor a plain object: whoever creates one has to call <see cref="Release"/> when it is done.
/// </para>
/// </remarks>
internal sealed class BatchMoveOperation : AbstractOperation
{
    private InventoryController _controller;
    private IReadOnlyList<PlannedMove> _moves;
    private BaseInventoryCommand _command;
    private List<ContainerRemoveResult> _removed = new();
    private List<ContainerAddResult> _added = new();

    /// <summary>What every item was in before the moves: the stash or the character's equipment.</summary>
    private Item[] _originRoots;

    /// <summary>Used by the interop to wrap an existing object.</summary>
    public BatchMoveOperation(IntPtr pointer)
        : base(pointer)
    {
    }

    /// <remarks>
    /// The request is built first and not when the game asks for it: without a request, which is what the game would get
    /// if building it threw there, it applies the moves locally and never tells the server.
    /// </remarks>
    internal BatchMoveOperation(InventoryController controller, IReadOnlyList<PlannedMove> moves)
        : this(controller, moves, CreateCommand(moves))
    {
    }

    private BatchMoveOperation(InventoryController controller, IReadOnlyList<PlannedMove> moves, BaseInventoryCommand command)
        : base(ClassInjector.DerivedConstructorPointer<BatchMoveOperation>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor(this, controller.GetAndIncrementNextOperationId(), controller);
        _controller = controller;
        _moves = moves;
        _command = command;
    }

    /// <summary>True while the events of a batch are raised and the inventory-wide listeners must not run.</summary>
    internal static bool HoldsListeners { get; private set; }

    /// <summary>Whether the moves failed in the client, which happens after the server has stored them.</summary>
    internal bool HasFailedLocally { get; private set; }

    /// <summary>Whether taking the moves back failed as well, so that the client no longer shows what the server has.</summary>
    internal bool IsInventoryBroken { get; private set; }

    /// <summary>The request that makes the server store the items at the given places.</summary>
    internal static BaseInventoryCommand CreateCommand(IEnumerable<PlannedMove> moves)
    {
        return new ApplyInventoryChangesOperation.ApplyInventoryChangesCommand
        {
            ChangedItems = moves.Select(move => new FlatItem
            {
                _id = move.Item.Id,
                _tpl = move.Item.TemplateId,
                parentId = (MongoID)move.To.Container.ParentItem.Id,
                slotId = move.To.Container.ID,
                location = SaveLocation(move)
            }).ToIl2CppList().Cast<Il2CppSystem.Collections.Generic.IEnumerable<FlatItem>>()
        };
    }

    /// <returns>Cells in a grid, the index in a magazine or ammo pack, nothing in a slot.</returns>
    private static UnparsedData SaveLocation(PlannedMove move)
    {
        return move.To switch
        {
            GridItemAddress address => ItemDeserializer.SaveItemLocation(address.LocationInGrid),

            // Only happens when the old places are restored. The game refuses to load a magazine whose stacks aren't numbered without gaps.
            StackSlotItemAddress { StackSlot: var stack } => ItemDeserializer.SaveItemLocation(stack.Items.TakeWhile(item => item.Id != move.Item.Id).Count()),
            _ => null
        };
    }

    /// <summary>Called by the game once the server has accepted the request. Always answers, whatever happens.</summary>
    public override void ExecuteInternal(Callback callback)
    {
        string problem;
        try
        {
            problem = Perform();
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("Moving the items failed: " + exception);
            problem = exception.Message;
        }

        if (problem != null) TakeBack();
        callback.Invoke(problem == null ? SuccessfulResult.New : new FailedResult(problem));
    }

    public override BaseInventoryCommand ToBaseInventoryCommand(string ownerId) => _command;

    /// <summary>For raids, where this operation is never used.</summary>
    public override InventoryOperationDescriptor ToDescriptor() => throw new NotSupportedException("Batches are only sent to the backend.");

    /// <summary>Called by the game once the operation is done, to raise the events.</summary>
    public override void Dispose()
    {
        if (Status != EOperationStatus.Succeeded || _added.Count == 0) return;
        try
        {
            RaiseEvents();
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("The items were moved, but the inventory screen may not show all of it: " + exception);
        }
        finally
        {
            HoldsListeners = false;
        }
    }

    /// <summary>Drops everything the operation refers to. It must not be used afterwards.</summary>
    internal void Release()
    {
        _controller = null;
        _moves = null;
        _command = null;
        _removed = null;
        _added = null;
        _originRoots = null;
        Controller = null;
    }

    /// <returns>What went wrong, or null.</returns>
    private string Perform()
    {
        // Afterwards it is too late: a worn backpack may have moved to the stash together with the item that was in it.
        _originRoots = new Item[_moves.Count];
        for (var i = 0; i < _originRoots.Length; i++) _originRoots[i] = RootOf(_moves[i].Item.CurrentAddress);
        var error = LayoutApplier.Perform(_moves, _removed, _added);
        if (error != null) return error.ToString();
        foreach (var removal in _removed) MarkGunAsChanged(removal.Address);
        foreach (var addition in _added) MarkGunAsChanged(addition.Address);
        return null;
    }

    private void TakeBack()
    {
        HasFailedLocally = true;
        try
        {
            LayoutApplier.TakeBack(_removed, _added);
        }
        catch (Exception exception)
        {
            IsInventoryBroken = true;
            Plugin.Log.LogError("The moves could not be taken back: " + exception);
        }
    }

    private void RaiseEvents()
    {
        // Items that come from the character change what it wears and carries, so for them everybody has to be told.
        var isWithinStash = _added.Select((addition, i) => RootOf(addition.Address) == _originRoots[i]).ToArray();
        for (var i = 0; i < _removed.Count; i++) RaiseBoth(_removed[i], isWithinStash[i]);
        for (var i = 0; i < _added.Count; i++) RaiseBoth(_added[i], isWithinStash[i]);
        HoldsListeners = false;

        if (!isWithinStash[^1]) return;
        var from = _removed[^1];
        var to = _added[^1];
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

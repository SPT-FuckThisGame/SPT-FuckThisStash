using System;
using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Decides which managed container each movable item goes to. Items left over lie loose in the stash.</summary>
internal sealed class Assignment
{
    private const int MaxEvictions = 8;

    /// <summary>Repack and eviction attempts per plan. Bounds the planning time without depending on the clock.</summary>
    private const int ImprovementAttempts = 6000;

    /// <summary>Swaps per plan, see <see cref="TrySwapInto"/>.</summary>
    private const int SwapAttempts = 500;

    /// <summary>Making room for loose items can undo a promotion, so the two alternate only a few times.</summary>
    private const int MaxPromotionRounds = 3;

    private readonly StashSnapshot _stash;
    private readonly Dictionary<ItemSnapshot, ContainerState> _states = new();
    private readonly List<ContainerState> _order = new();

    private readonly ContainerTypes _types;

    /// <summary>Position of every item, by index. A movable item without a container is loose.</summary>
    private readonly Placement[] _placements;

    private readonly List<ItemSnapshot> _loose = new();

    /// <summary>Swaps for which the target has nothing that could make room, by target, source and size. Valid until the next change.</summary>
    private readonly HashSet<(ContainerState Target, ContainerState Source, int Cells)> _hopelessSwaps = new();

    /// <param name="movable">Items that may change their container. All others keep their cells.</param>
    /// <param name="containers">Managed containers that can take part.</param>
    /// <param name="types">What those containers take.</param>
    /// <param name="stuck">Items that must stay in their current container although they break its rules.</param>
    /// <param name="start">What the containers hold at first.</param>
    /// <param name="contents">Positions by item index that <paramref name="start"/> refers to: the current ones, or those of an earlier plan.</param>
    /// <param name="fillOrder">Order in which items are offered to the containers.</param>
    internal Assignment(StashSnapshot stash, IReadOnlyCollection<ItemSnapshot> movable,
        IReadOnlyCollection<ItemSnapshot> containers, ContainerTypes types, ISet<ItemSnapshot> stuck, StartingPoint start, Placement[] contents, IComparer<ItemSnapshot> fillOrder)
    {
        _stash = stash;
        _types = types;
        _placements = new Placement[stash.Items.Count];
        foreach (var item in stash.Items) _placements[item.Index] = item.Position;
        foreach (var item in movable) _placements[item.Index] = default;
        foreach (var container in containers) AddState(container);
        _order.Sort(CompareStates);

        var movableSet = new HashSet<ItemSnapshot>(movable);
        foreach (var state in _order) SeedFixedItems(state, movableSet);
        foreach (var item in movable) SeedMovableItem(item, contents[item.Index], stuck, start);
        foreach (var state in _order)
        {
            if (state.Settings.OneOfEach) SeedSet(state, movable, contents, stuck);
        }

        foreach (var item in movable)
        {
            if (_placements[item.Index].Container == null) _loose.Add(item);
        }

        _loose.Sort(fillOrder);
    }

    internal IReadOnlyList<ContainerState> Containers => _order;

    /// <summary>Movable items that no container took.</summary>
    internal IReadOnlyList<ItemSnapshot> Loose => _loose;

    internal Placement PlacementOf(ItemSnapshot item) => _placements[item.Index];

    /// <summary>Fills the containers, then rearranges them as long as that brings in more items.</summary>
    internal void Run()
    {
        foreach (var state in _order) _loose.RemoveAll(item => TryPlace(item, state));

        var attempts = ImprovementAttempts;
        var swaps = 0;
        PlaceLooseItems(ref attempts);
        for (var round = 0; round < MaxPromotionRounds && PromoteItems(ref attempts, ref swaps); round++) PlaceLooseItems(ref attempts);

        // Only now, so that swaps never decide which items find room at all.
        swaps = SwapAttempts;
        if (PromoteItems(ref attempts, ref swaps)) PlaceLooseItems(ref attempts);
    }

    private void PlaceLooseItems(ref int attempts)
    {
        var hopeless = new HashSet<(int Template, bool IsFir, int Cells)>();
        for (var i = 0; i < _loose.Count && attempts > 0; i++)
        {
            var item = _loose[i];
            var kind = (item.Template, item.IsFir, item.Cells);
            if (!item.IsContainer && hopeless.Contains(kind)) continue;
            if (TryMakeRoomAnywhere(item, ref attempts)) _loose.RemoveAt(i--);
            else hopeless.Add(kind);
        }
    }

    /// <summary>Moves stored items to better containers as far as those have room, see <see cref="IsBetter"/>.</summary>
    /// <remarks>Needed because items that start inside a container are otherwise never compared with other containers.</remarks>
    private bool PromoteItems(ref int attempts, ref int swaps)
    {
        var isPromoted = false;
        // Of several equal containers the fullest one is full before the next gets anything.
        foreach (var target in BestFirst(_order))
        {
            var candidates = new List<ItemSnapshot>();
            foreach (var state in _order)
            {
                if (!IsBetter(target, state)) continue;
                candidates.AddRange(state.Items.FindAll(item => !state.Anchored.Contains(item) && Takes(target, item)));
            }

            candidates.Sort(ItemOrder.BulkyFirst);
            foreach (var item in candidates)
            {
                var source = _states[_placements[item.Index].Container];
                var maySwap = CompareKind(target, source) > 0;
                if (target.FreeCells < item.Cells && !maySwap) continue;
                var previous = Detach(item);
                if (TryPlace(item, target) || (attempts-- > 0 && TryRepackWith(item, target)) || (maySwap && swaps > 0 && TrySwapInto(item, target, source, ref swaps)))
                {
                    isPromoted = true;
                    _hopelessSwaps.Clear();
                }
                else
                {
                    Attach(item, previous);
                }
            }
        }

        return isPromoted;
    }

    /// <summary>
    /// A higher priority is better. When it is equal, containers for special items are filled first,
    /// those the game made for them before those the user limited to them. Then come containers
    /// inside other containers, because room in the outer ones is more useful, then larger ones before smaller ones, and
    /// finally the fuller one of two that are equal otherwise.
    /// <see cref="PlanScore"/> compares plans in the same order.
    /// </summary>
    private bool IsBetter(ContainerState target, ContainerState current)
    {
        var result = CompareKind(target, current);
        return result > 0 || (result == 0 && target.FreeCells < current.FreeCells);
    }

    /// <summary>Everything <see cref="IsBetter"/> considers except for how full the containers are.</summary>
    /// <returns>Positive when <paramref name="target"/> is better, 0 when both are equal.</returns>
    private int CompareKind(ContainerState target, ContainerState current)
    {
        var result = (int)target.Settings.Priority - (int)current.Settings.Priority;
        if (result != 0) return result;
        var specialty = _types.SpecialtyOf(target.Container);
        result = specialty.CompareTo(_types.SpecialtyOf(current.Container));
        if (result != 0) return result;
        // What lies in a wallet stays there, even if a larger case for valuables would take it, too. And one container may
        // be limited to ammo, the other to anything found in raid.
        if (specialty > 0 && (target.Settings.Fir != current.Settings.Fir || _types.AllowedCount(target.Container) > _types.AllowedCount(current.Container))) return -1;
        result = IsNested(target).CompareTo(IsNested(current));
        return result != 0 ? result : target.Container.StorageCells.CompareTo(current.Container.StorageCells);
    }

    /// <summary>The order in which <see cref="IsBetter"/> ranks containers.</summary>
    private ContainerState[] BestFirst(IEnumerable<ContainerState> states)
    {
        return states.OrderByDescending(state => state.Settings.Priority).ThenByDescending(state => _types.SpecialtyOf(state.Container))
            .ThenByDescending(IsNested).ThenByDescending(state => state.Container.StorageCells).ThenBy(state => state.FreeCells).ToArray();
    }

    /// <remarks>A managed container that is loose at the moment has no placement.</remarks>
    private bool IsNested(ContainerState state)
    {
        var parent = _placements[state.Container.Index].Container;
        return parent != null && parent != _stash.Root;
    }

    #region Setup

    private void AddState(ItemSnapshot container)
    {
        var state = new ContainerState(container);
        _states.Add(container, state);
        _order.Add(state);
    }

    /// <summary>
    /// Order in which items are offered to the containers at first: highest priority, then the pickiest container by its
    /// rules, so that general storage is left for items nothing else takes. That packs best; which of several suitable
    /// containers is preferred in the end is up to <see cref="IsBetter"/>.
    /// </summary>
    private int CompareStates(ContainerState x, ContainerState y)
    {
        var result = y.Settings.Priority.CompareTo(x.Settings.Priority);
        if (result == 0) result = _types.AllowedCount(x.Container).CompareTo(_types.AllowedCount(y.Container));
        if (result == 0) result = (x.Settings.Fir == FirFilter.Any).CompareTo(y.Settings.Fir == FirFilter.Any);
        if (result == 0) result = y.Container.StorageCells.CompareTo(x.Container.StorageCells);
        return result != 0 ? result : string.CompareOrdinal(x.Container.Id, y.Container.Id);
    }

    private static void SeedFixedItems(ContainerState state, HashSet<ItemSnapshot> movable)
    {
        foreach (var item in state.Container.Children)
        {
            if (movable.Contains(item)) continue;
            state.Fixed.Add(item);
            state.Add(item, item.Position);
        }
    }

    private void SeedMovableItem(ItemSnapshot item, Placement placement, ISet<ItemSnapshot> stuck, StartingPoint start)
    {
        if (placement.Container == null || !_states.TryGetValue(placement.Container, out var state)) return;
        if (state.Settings.OneOfEach) return;
        var isKept = item.IsContainer && state.Settings.Nested == NestedContainers.Keep;
        var isAnchored = isKept || stuck.Contains(item);
        if (isAnchored) state.Anchored.Add(item);
        var staysAtStart = start == StartingPoint.CurrentContents || (start == StartingPoint.NestedContainers && item.IsContainer);
        if (isAnchored || (staysAtStart && !state.Settings.IsViolatedBy(item))) Attach(item, placement);
    }

    /// <summary>
    /// Gives a container that holds one of each item its items, whatever other containers would like to have. They are
    /// anchored, because nothing that follows may take them out or add another copy.
    /// </summary>
    /// <remarks>Comes after the other containers are seeded: what may enter also depends on where the container itself lies.</remarks>
    private void SeedSet(ContainerState state, IReadOnlyCollection<ItemSnapshot> movable, Placement[] contents, ISet<ItemSnapshot> stuck)
    {
        var present = new HashSet<int>(state.Fixed.Where(item => IsAllowed(state, item)).Select(item => item.Template));
        foreach (var item in movable)
        {
            if (contents[item.Index].Container != state.Container || IsInSet(item)) continue;
            if (!stuck.Contains(item) && (!IsAllowed(state, item) || !present.Add(item.Template))) continue;
            state.Anchored.Add(item);
            Attach(item, contents[item.Index]);
        }

        // When there is not enough room for all of them, small ones first leaves the fewest out.
        var missing = movable.Where(item => !stuck.Contains(item) && !IsInSet(item) && IsAllowed(state, item) && !present.Contains(item.Template))
            .GroupBy(item => item.Template).Select(copies => copies.First()).OrderBy(item => item.Cells).ThenBy(item => item.Index).ToArray();
        foreach (var item in missing) TryAddToSet(item, state);
    }

    private void TryAddToSet(ItemSnapshot item, ContainerState state)
    {
        var source = _placements[item.Index].Container is { } container ? _states[container] : null;
        var previous = source != null ? Detach(item) : default;
        if (TryInsert(item, state) || TryRepackWith(item, state))
        {
            source?.Anchored.Remove(item);
            state.Anchored.Add(item);
        }
        else if (source != null)
        {
            Attach(item, previous);
        }
    }

    /// <summary>Whether another container that holds one of each item has it already.</summary>
    private bool IsInSet(ItemSnapshot item)
    {
        var container = _placements[item.Index].Container;
        return container != null && _states[container].Settings.OneOfEach;
    }

    #endregion

    #region Placing

    private void Attach(ItemSnapshot item, Placement placement)
    {
        var state = _states[placement.Container];
        state.Add(item, placement);
        state.Items.Add(item);
        _placements[item.Index] = placement;
    }

    private Placement Detach(ItemSnapshot item)
    {
        var placement = _placements[item.Index];
        var state = _states[placement.Container];
        state.Remove(item, placement);
        state.Items.Remove(item);
        _placements[item.Index] = default;
        return placement;
    }

    private bool TryPlace(ItemSnapshot item, ContainerState state) => Takes(state, item) && TryInsert(item, state);

    private bool TryInsert(ItemSnapshot item, ContainerState state)
    {
        for (var grid = 0; grid < state.GridCount; grid++)
        {
            if (state.IsFull(grid, item.Cells)) continue;
            if (!_stash.Filters.Accepts(state.Container.Grids[grid].Filter, item.Template)) continue;
            if (!state.TryFind(item, grid, out var placement) || !CanEnter(item, state.Container, grid)) continue;
            Attach(item, placement);
            return true;
        }

        return false;
    }

    /// <remarks>A container that holds one of each item got them in <see cref="SeedSet"/> and takes nothing after that.</remarks>
    private bool Takes(ContainerState state, ItemSnapshot item) => !state.Settings.OneOfEach && IsAllowed(state, item);

    private bool IsAllowed(ContainerState state, ItemSnapshot item)
    {
        return _types.Allows(state.Container, item.Template) && state.Settings.Allows(item);
    }

    /// <summary>Checks everything that depends on where the container itself lies: loops, inherited exclusions and nested backpacks.</summary>
    private bool CanEnter(ItemSnapshot item, ItemSnapshot container, int grid)
    {
        var backpacks = 0;
        while (container != null && container != _stash.Root)
        {
            if (container == item || IsExcluded(item, container.Grids[grid].Filter)) return false;
            if (container.IsBackpack) backpacks++;
            var placement = _placements[container.Index];
            container = placement.Container;
            grid = placement.Grid;
        }

        if (_stash.MaxNestedBackpacks <= 0 || !item.IsContainer) return true;
        var added = NestedBackpacks(item);
        return added == 0 || backpacks + added <= _stash.MaxNestedBackpacks;
    }

    private bool IsExcluded(ItemSnapshot item, int filter)
    {
        if (_stash.Filters.Excludes(filter, item.Template)) return true;
        foreach (var child in ContentsOf(item))
        {
            if (IsExcluded(child, filter)) return true;
        }

        return false;
    }

    private int NestedBackpacks(ItemSnapshot item)
    {
        var deepest = 0;
        foreach (var child in ContentsOf(item)) deepest = Math.Max(deepest, NestedBackpacks(child));
        return item.IsBackpack ? deepest + 1 : deepest;
    }

    private IEnumerable<ItemSnapshot> ContentsOf(ItemSnapshot item)
    {
        if (!_states.TryGetValue(item, out var state))
        {
            foreach (var child in item.Children) yield return child;
            yield break;
        }

        foreach (var child in state.Fixed) yield return child;
        foreach (var child in state.Items) yield return child;
    }

    #endregion

    #region Improving

    private bool TryMakeRoomAnywhere(ItemSnapshot item, ref int attempts)
    {
        foreach (var state in _order)
        {
            if (!Takes(state, item)) continue;
            if (TryPlace(item, state)) return true;
            if (attempts-- <= 0) return false;
            if (TryRepackWith(item, state) || TryEvictFor(item, state)) return true;
        }

        return false;
    }

    /// <summary>Uses scattered free cells by packing the container again together with the new item.</summary>
    private bool TryRepackWith(ItemSnapshot item, ContainerState state)
    {
        if (state.FreeCells < item.Cells || !CanEnter(item, state.Container, 0)) return false;
        var contents = new List<ItemSnapshot>(state.Items) { item };
        var arranged = GridLayout.TryArrangeDense(state.Container, contents, state.Fixed, _stash.Filters);
        if (arranged == null) return false;
        contents.RemoveAt(contents.Count - 1);
        foreach (var other in contents) Detach(other);
        foreach (var pair in arranged) Attach(pair.Key, pair.Value);
        return true;
    }

    /// <summary>Moves items that also fit elsewhere out of the way. Changes nothing unless the new item gets in.</summary>
    private bool TryEvictFor(ItemSnapshot item, ContainerState state)
    {
        var candidates = state.Items.FindAll(other => other != item && !state.Anchored.Contains(other) && HasAlternative(other, state));
        candidates.Sort(ItemOrder.BulkyFirst);
        var evicted = new List<KeyValuePair<ItemSnapshot, Placement>>();
        foreach (var candidate in candidates)
        {
            if (evicted.Count == MaxEvictions) break;
            var previous = Detach(candidate);
            if (!TryPlaceOutside(candidate, state))
            {
                Attach(candidate, previous);
                continue;
            }

            evicted.Add(new KeyValuePair<ItemSnapshot, Placement>(candidate, previous));
            if (TryPlace(item, state)) return true;
        }

        for (var i = evicted.Count - 1; i >= 0; i--)
        {
            Detach(evicted[i].Key);
            Attach(evicted[i].Key, evicted[i].Value);
        }

        return false;
    }

    /// <summary>
    /// Makes room for an item that only few containers take, such as a case, by moving items that others take as well.
    /// They only go to containers that are better than <paramref name="source"/>, where the new item comes from. Changes
    /// nothing unless the new item gets in.
    /// </summary>
    private bool TrySwapInto(ItemSnapshot item, ContainerState target, ContainerState source, ref int swaps)
    {
        if (_hopelessSwaps.Contains((target, source, item.Cells)) || !CanEnter(item, target.Container, 0)) return false;
        var others = BestFirst(_order.Where(state => state != target && state.FreeCells > 0 && CompareKind(state, source) > 0));
        var evicted = new List<KeyValuePair<ItemSnapshot, Placement>>();
        foreach (var candidate in target.Items.Where(other => !target.Anchored.Contains(other)).OrderBy(other => other.Cells).ThenBy(other => other.Index).ToArray())
        {
            var missing = item.Cells - target.FreeCells;
            if (missing <= 0 || candidate.Cells > missing) break;
            var previous = Detach(candidate);
            if (Array.Exists(others, state => TryPlace(candidate, state))) evicted.Add(new KeyValuePair<ItemSnapshot, Placement>(candidate, previous));
            else Attach(candidate, previous);
        }

        // Often nothing in a full container can go anywhere better. That must not count, or it uses up all swaps.
        if (evicted.Count == 0)
        {
            _hopelessSwaps.Add((target, source, item.Cells));
            return false;
        }

        swaps--;
        if (TryPlace(item, target) || TryRepackWith(item, target)) return true;
        for (var i = evicted.Count - 1; i >= 0; i--)
        {
            Detach(evicted[i].Key);
            Attach(evicted[i].Key, evicted[i].Value);
        }

        return false;
    }

    private bool HasAlternative(ItemSnapshot item, ContainerState current)
    {
        foreach (var state in _order)
        {
            if (state != current && state.FreeCells >= item.Cells && Takes(state, item)) return true;
        }

        return false;
    }

    private bool TryPlaceOutside(ItemSnapshot item, ContainerState current)
    {
        foreach (var state in _order)
        {
            if (state != current && TryPlace(item, state)) return true;
        }

        return false;
    }

    #endregion
}

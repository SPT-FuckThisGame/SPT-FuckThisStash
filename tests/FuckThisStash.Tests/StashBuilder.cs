using System.Collections.Generic;
using System.Linq;
using FuckThisStash.Planning;

namespace FuckThisStash.Tests;

/// <summary>Builds small stashes for tests. Every container takes every template unless told otherwise.</summary>
internal sealed class StashBuilder
{
    private readonly List<string> _templates = new();
    private readonly List<(int Filter, string Template)> _rejected = new();
    private readonly List<(int Filter, string Template)> _excluded = new();
    private readonly List<ItemSnapshot> _items = new();
    private readonly List<ItemSnapshot> _incoming = new();
    private readonly int _maxNestedBackpacks;
    private int _filters = 1;

    internal StashBuilder(int width, int height, int maxNestedBackpacks = 0)
    {
        _maxNestedBackpacks = maxNestedBackpacks;
        Root = new ItemSnapshot { Id = "stash", TemplateId = "stash", Grids = [new GridSnapshot(width, height, 0)] };
    }

    internal ItemSnapshot Root { get; }

    internal static ContainerSettings Managed(ContainerPriority priority = ContainerPriority.Medium, FirFilter fir = FirFilter.Any,
        NestedContainers nested = NestedContainers.Keep, bool whenLocked = false, bool oneOfEach = false, params int[] denied)
    {
        var allowed = Enumerable.Range(0, 64).Select(template => !denied.Contains(template)).ToArray();
        return new ContainerSettings { ManageWhenLocked = whenLocked, OneOfEach = oneOfEach, Priority = priority, Fir = fir, Nested = nested, AllowedTemplates = allowed };
    }

    internal int Template(string name)
    {
        if (!_templates.Contains(name)) _templates.Add(name);
        return _templates.IndexOf(name);
    }

    internal ItemSnapshot Item(string template, int width, int height, ItemSnapshot parent, int x, int y, bool fir = false,
        PinState pin = PinState.Free, string id = null)
    {
        return Add(new ItemSnapshot
        {
            Id = id ?? $"{template}-{_items.Count:000}", Template = Template(template), TemplateId = template, Width = width, Height = height,
            IsFir = fir, Pin = pin, Position = new Placement(parent, 0, x, y, false)
        });
    }

    internal ItemSnapshot Container(string template, int width, int height, int innerWidth, int innerHeight, ItemSnapshot parent, int x, int y,
        ContainerSettings settings = null, PinState pin = PinState.Free, bool backpack = false, bool folded = false, bool fir = false)
    {
        return Add(new ItemSnapshot
        {
            Id = $"{template}-{_items.Count:000}", Template = Template(template), TemplateId = template, Width = width, Height = height,
            Grids = [new GridSnapshot(innerWidth, innerHeight, _filters++)], Settings = settings, Pin = pin, IsFir = fir, IsBackpack = backpack,
            IsFolded = folded, Position = new Placement(parent, 0, x, y, false)
        });
    }

    /// <summary>An item that is not in the stash yet.</summary>
    internal ItemSnapshot Incoming(string template, int width, int height, bool fir = false, string id = null)
    {
        return AddIncoming(new ItemSnapshot
        {
            Id = id ?? $"{template}-in-{_incoming.Count:000}", Template = Template(template), TemplateId = template, Width = width, Height = height, IsFir = fir
        });
    }

    internal ItemSnapshot IncomingContainer(string template, int width, int height, int innerWidth, int innerHeight, ContainerSettings settings)
    {
        return AddIncoming(new ItemSnapshot
        {
            Id = $"{template}-in-{_incoming.Count:000}", Template = Template(template), TemplateId = template, Width = width, Height = height,
            Grids = [new GridSnapshot(innerWidth, innerHeight, _filters++)], Settings = settings
        });
    }

    internal void Reject(ItemSnapshot container, string template) => _rejected.Add((container.Grids[0].Filter, template));

    /// <summary>Bans the template at any depth inside the container, as an excluded filter does.</summary>
    internal void Exclude(ItemSnapshot container, string template) => _excluded.Add((container.Grids[0].Filter, template));

    internal StashSnapshot Build()
    {
        var filters = new FilterTable(_filters, _templates.Count);
        for (var filter = 0; filter < _filters; filter++)
        {
            for (var template = 0; template < _templates.Count; template++)
            {
                var excluded = _excluded.Contains((filter, _templates[template]));
                filters.Set(filter, template, !excluded && !_rejected.Contains((filter, _templates[template])), excluded);
            }
        }

        return new StashSnapshot(Root, filters, _maxNestedBackpacks, _incoming);
    }

    private ItemSnapshot AddIncoming(ItemSnapshot item)
    {
        _incoming.Add(item);
        return item;
    }

    private ItemSnapshot Add(ItemSnapshot item)
    {
        item.Position.Container.Children.Add(item);
        _items.Add(item);
        return item;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using SPTushonka.Reflection.Il2Cpp;

namespace FuckThisStash.Inventory;

/// <summary>What the traders pay for an item, in roubles.</summary>
/// <remarks>The approach is taken from StashManagementHelper by Markosz (MIT, see THIRD_PARTY_NOTICES.md).</remarks>
internal sealed class TraderValues
{
    private readonly Trader[] _traders;

    private TraderValues(Trader[] traders)
    {
        _traders = traders;
    }

    /// <summary>Loads missing price data first; without it traders offer nothing.</summary>
    internal static async Task<TraderValues> LoadAsync()
    {
        var session = ItemUiContext.Instance.Session;
        var traders = session.Traders.Where(trader => !trader.Settings.AvailableInRaid).ToArray();
        foreach (var trader in traders)
        {
            if (trader._supplyData != null) continue;
            var result = await session.GetSupplyData(trader.Id).AsManaged();
            if (result.Succeed) trader._supplyData = result.Value;
            else Plugin.Log.LogWarning($"No prices from trader {trader.Id}: {result.Error}");
        }

        return new TraderValues(traders);
    }

    /// <summary>The best offer, or zero when no trader buys the item.</summary>
    internal double ValueOf(Item item)
    {
        var best = 0d;
        foreach (var trader in _traders)
        {
            if (trader.GetUserItemPrice(item) is not { HasValue: true } offer) continue;
            var price = offer.Value;
            var rate = 1d;
            if (price.CurrencyId.HasValue) trader._supplyData?.CurrencyCourses.TryGetValue(price.CurrencyId.Value, out rate);
            best = Math.Max(best, price.Amount * rate);
        }

        return best;
    }
}

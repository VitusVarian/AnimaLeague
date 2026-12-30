using System.Collections.Concurrent;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Cadiro Perandus Tattoo Vendor placed in BOTH Karui Shores (via <see cref="GameEvents.ExtraTownNpcs"/>)
/// and the player's Hideout by default (via <see cref="GameEvents.ClientReady"/>).
/// <para>
/// Opens the NATIVE PoE Buy Window via <c>S→C 0x00c0</c> (<see cref="NpcShops.Tab"/>, manager 1) +
/// <c>S→C 0x008c</c>, so purchases flow directly through <c>VendorsFeature</c>'s native <c>C→S 0x0088</c>
/// handler with <c>Item.Price = [(Gold, price)]</c> and live gold HUD refresh.
/// Uses entity-ID tracking so clicks never collide with Atlas Perandus Anomaly's Cadiro (<c>NPCTalk 3784</c>).
/// Stock includes current + legacy Honoured Tattoos, excludes any <c>DNT</c> tattoos and any class-specific
/// (<c>Forbidden Tattoo of the ...</c>) tattoos.
/// Gold pricing (baseline 100,000 gold / map):
///   - Tier 1 (Common Utility):   100,000 (1 map)
///   - Tier 2 (Build-Enabling):   400,000 (4 maps)
///   - Tier 3 (High Impact):    1,000,000 (10 maps)
///   - Tier 4 (Chase/Honoured): 2,000,000 (20 maps)
///   - 7-Adjacent (Makanga):   10,000,000 (100 maps)
/// </para>
/// </summary>
public static class CadiroVendor
{
    public const string CadiroNpcPath = "Metadata/NPC/Epilogue/CadiroVendorRandomContent";
    const ushort KaruiShoresHash = StashCatalog.KaruiShores;
    const int ShopWidth = 12;
    const int ShopHeight = 11;
    const int ItemsPerTab = ShopWidth * ShopHeight;

    // Track object IDs spawned by Anima so we never hijack Atlas Perandus Cadiro.
    static readonly ConcurrentDictionary<Player, HashSet<uint>> AnimaCadiroIds = new();

    static readonly string[] ExcludedClassSubstrings =
    [
        "DNT",
        "Forbidden Tattoo of the", // 3.29.3c class-specific tattoos (Ranger, Duelist, Marauder, Templar, Witch, Shadow, Scion)
        "OfTheMarauder", "OfTheRanger", "OfTheWitch", "OfTheDuelist",
        "OfTheTemplar", "OfTheShadow", "OfTheScion",
    ];

    static readonly string[] Tier4Keywords =
    [
        "Honoured Tattoo of the Hunter",
        "Honoured Tattoo of the Warlord",
        "Honoured Tattoo of the Wise",
        "Honoured Tattoo of the Mountain",
        "Honoured Tattoo of the Barbarian",
        "Honoured Tattoo of the Storm",
        "Honoured Tattoo of the Flock",
        "Honoured Tattoo of the Hatungo",
        "Honoured Tattoo of the Pa",
        "Honoured Tattoo of the Berserker",
        "Honoured Tattoo of the Flood",
        "Journey Tattoo",
        "Additional Projectile",
        "Skill Gem Level",
    ];

    static readonly string[] Tier3Keywords =
    [
        "Reservation", "Aura", "Maximum", "Strike", "Curse", "Brand", "Minion",
        "Honoured Tattoo of the Oak", "Honoured Tattoo of the Turtle",
        "Honoured Tattoo of the Sky", "Honoured Tattoo of the Dove",
        "Honoured Tattoo of the Tuatara", "Honoured Tattoo of the Pillager",
    ];

    static readonly string[] Tier2Keywords =
    [
        "Chaos", "Suppress", "Flask", "Critical", "Attack Speed", "Cast Speed",
        "Movement", "Avoid", "Cooldown", "Leech", "Warcry", "Freeze", "Maim", "Blind",
    ];

    public static void Register(string owner, Func<AnimaSettings> getSettings, IModContext mod)
    {
        // Place Cadiro in Karui Shores alongside stash/bench.
        GameEvents.ExtraTownNpcs.Add(owner, player =>
        {
            if (player.Layout.Hash != KaruiShoresHash) return [];
            var spot = WorldOf(player).FindOpenSpot((755, 785), minRadius: 2, maxRadius: 12) ?? (756, 786);
            return [new NpcCatalog.Placement(CadiroNpcPath, spot.X, spot.Y, 3.14f)];
        });

        // Spawn Cadiro as a real clickable NPC in every player hideout by default.
        // ClientReady (unlike HideoutReady) also runs on SameInstanceReload (e.g. after /ascend)
        // and when re-entering an already-generated hideout instance, matching SpawnTownNpcs.
        GameEvents.ClientReady.Add(owner, async player =>
        {
            if (HideoutCatalog.ByArea(player.Layout.Hash) is null)
                return;
            lock (player.Npcs)
                if (player.Npcs.Values.Any(n => string.Equals(n.Npc.Id, CadiroNpcPath, StringComparison.OrdinalIgnoreCase)))
                    return;
            if (Npcs.Find(CadiroNpcPath) is not { Supported: true } npc)
            {
                mod.Log($"[anima] hideout Cadiro NPC definition not supported: {CadiroNpcPath}");
                return;
            }
            var world = WorldOf(player);
            var spot = world.FindOpenSpot(world.Spawn, minRadius: 4, maxRadius: 14);
            if (spot is null) return;
            uint id = await SpawnNpc(player, npc, spot.Value.X, spot.Value.Y, 3.14f);
            if (id != 0)
                TrackId(player, id);
        });

        GameEvents.PlayerLeaving.Add(owner, (player, reason) =>
        {
            _ = reason;
            AnimaCadiroIds.TryRemove(player, out _);
            return Task.CompletedTask;
        });

        // Intercept clicks on our Cadiro NPC and open the native PoE gold Buy window.
        GameEvents.NpcTalk.Add(owner, async (player, entityId, npc) =>
        {
            if (!IsAnimaCadiro(player, entityId, npc)) return false;
            await OpenNativeTattooShopAsync(player, entityId, npc, getSettings(), mod);
            return true;
        });

        // Chat commands remain available for fast filtering & quick command purchase.
        GameEvents.Command(owner, "tattoos", "/tattoos [search] — browse Cadiro's Tattoo stock & gold prices", async (conn, args) =>
        {
            await ShowTattooCatalogSummaryAsync(conn, getSettings(), mod, args.Length > 0 ? string.Join(' ', args) : null);
        });

        GameEvents.Command(owner, "buy_tattoo", "/buy_tattoo <exact tattoo name> — buy a Tattoo from Cadiro for gold", async (conn, args) =>
        {
            string query = string.Join(' ', args).Trim();
            if (string.IsNullOrEmpty(query))
            {
                await PlayerOf(conn).Tell("[Cadiro] Usage: /buy_tattoo <tattoo name>");
                return;
            }
            await BuyTattooAsync(conn, query, getSettings(), mod);
        });
    }

    public static bool IsEligibleTattoo(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (name.Contains("DNT", StringComparison.OrdinalIgnoreCase)) return false;
        foreach (string excluded in ExcludedClassSubstrings)
            if (name.Contains(excluded, StringComparison.OrdinalIgnoreCase))
                return false;
        return true;
    }

    public static uint ComputeGoldPrice(string tattooName, double multiplier)
    {
        uint basePrice;
        // 7-adjacent-skill (Makanga) tattoos: 10,000,000 gold (100 maps).
        if (tattooName.Contains("Makanga", StringComparison.OrdinalIgnoreCase))
            basePrice = 10_000_000;
        else if (Tier4Keywords.Any(k => tattooName.Contains(k, StringComparison.OrdinalIgnoreCase)))
            basePrice = 2_000_000;
        else if (Tier3Keywords.Any(k => tattooName.Contains(k, StringComparison.OrdinalIgnoreCase)))
            basePrice = 1_000_000;
        else if (Tier2Keywords.Any(k => tattooName.Contains(k, StringComparison.OrdinalIgnoreCase)))
            basePrice = 400_000;
        else
            basePrice = 100_000;

        double scaled = Math.Round(basePrice * Math.Clamp(multiplier, 0.1, 10.0));
        return (uint)Math.Clamp(scaled, 1, uint.MaxValue);
    }

    static bool IsAnimaCadiro(Player player, uint entityId, SpawnedNpc npc)
    {
        if (!string.Equals(npc.Npc.Id, CadiroNpcPath, StringComparison.OrdinalIgnoreCase))
            return false;
        if (player.Layout.Hash == KaruiShoresHash)
            return true;
        return AnimaCadiroIds.TryGetValue(player, out var set) && set.Contains(entityId);
    }

    static void TrackId(Player player, uint id)
    {
        var set = AnimaCadiroIds.GetOrAdd(player, _ => []);
        lock (set) set.Add(id);
    }

    static List<(ItemCatalog.BaseType Base, uint Price)> GetStock(Player player, AnimaSettings settings)
    {
        var catalog = ItemsFor(player);
        var list = new List<(ItemCatalog.BaseType, uint)>();
        foreach (var type in catalog.All)
        {
            if (!type.Name.Contains("Tattoo", StringComparison.OrdinalIgnoreCase)) continue;
            if (!IsEligibleTattoo(type.Name)) continue;
            list.Add((type, ComputeGoldPrice(type.Name, settings.TattooGoldPriceMultiplier)));
        }
        return list.OrderBy(e => e.Item2).ThenBy(e => e.Item1.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    static List<NpcShops.ShopTab> BuildTattooTabs(Player player, AnimaSettings settings, out string? error)
    {
        error = null;
        var catalog = ItemsFor(player);
        var goldType = catalog.ById(ItemDrops.GoldId);
        if (goldType is null)
        {
            error = $"Gold currency '{ItemDrops.GoldId}' not found in catalog.";
            return [];
        }

        var items = ItemsOf(player);
        var stock = GetStock(player, settings);

        (string Name, uint Colour, Func<string, uint, bool> Match)[] tiers =
        [
            ("Makanga",  0xFFFFB000, (name, _) => name.Contains("Makanga", StringComparison.OrdinalIgnoreCase)),
            ("Honoured", 0xFFD060FF, (name, price) => !name.Contains("Makanga", StringComparison.OrdinalIgnoreCase) && price >= 2_000_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1),
            ("Tier 3",   0xFF40C0FF, (name, price) => !name.Contains("Makanga", StringComparison.OrdinalIgnoreCase) && price >= 1_000_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1 && price < 2_000_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1),
            ("Tier 2",   0xFF60E060, (name, price) => !name.Contains("Makanga", StringComparison.OrdinalIgnoreCase) && price >= 400_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1 && price < 1_000_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1),
            ("Tier 1",   0xFFD8D8D8, (name, price) => !name.Contains("Makanga", StringComparison.OrdinalIgnoreCase) && price < 400_000 * Math.Clamp(settings.TattooGoldPriceMultiplier, 0.1, 10.0) - 1),
        ];

        var tabs = new List<NpcShops.ShopTab>();
        foreach (var (label, colour, match) in tiers)
        {
            var entries = stock.Where(s => match(s.Base.Name, s.Price)).ToList();
            for (int offset = 0; offset < entries.Count; offset += ItemsPerTab)
            {
                var slice = entries.Skip(offset).Take(ItemsPerTab).ToList();
                var placed = new List<InventoryItem>(slice.Count);
                for (int i = 0; i < slice.Count; i++)
                {
                    var (bt, price) = slice[i];
                    var item = ItemCatalog.Create(bt) with
                    {
                        StackSize = 1,
                        ItemLevel = 83,
                        Price = [(goldType.Hash, price)],
                    };
                    byte x = (byte)(i % ShopWidth);
                    byte y = (byte)(i / ShopWidth);
                    placed.Add(new InventoryItem(items.NewItemId(), x, y, item));
                }
                string tabName = offset == 0 ? label : $"{label} {offset / ItemsPerTab + 1}";
                tabs.Add(new NpcShops.ShopTab(tabName, placed, colour));
            }
        }
        return tabs;
    }

    static async Task OpenNativeTattooShopAsync(Player player, uint entityId, SpawnedNpc npc, AnimaSettings settings, IModContext mod)
    {
        var tabs = BuildTattooTabs(player, settings, out string? error);
        if (error is not null || tabs.Count == 0)
        {
            mod.Log($"[anima] Cadiro native shop fallback to chat: {error ?? "no eligible tattoos"}");
            await ShowTattooCatalogSummaryAsync(player, settings, mod);
            return;
        }

        var tabIds = tabs.Select((_, i) => NpcShops.FirstTabId + (uint)i).ToList();
        var itemMap = tabs
            .SelectMany((t, i) => t.Items.Select(item => (Tab: tabIds[i], Item: item)))
            .ToDictionary(p => p.Item.Id);

        var shop = new OpenShop(npc, itemMap)
        {
            RefreshBalance = async p => await Send(p, InstanceEntities.Gold(PersonalStashOf(p).Gold), "0x02aa Cadiro gold balance"),
        };

        lock (player.Npcs)
        {
            if (player.Sale is not null || player.Trade is not null)
                return;
            player.TalkingTo = entityId;
            player.Shop = shop;
            player.InNpcTalk = false;
            player.NpcWindowOpen = true;
        }

        for (int i = 0; i < tabs.Count; i++)
        {
            await Send(player,
                InstanceInventories.AddInventory(tabIds[i], NpcShops.Tab, NpcShops.Manager, tabs[i].Items),
                $"0x00c0 Cadiro Tattoo tab {tabIds[i]} \"{tabs[i].Name}\": {tabs[i].Items.Count} tattoos");
        }

        await Send(player,
            InstanceNpcs.Dialogue(entityId, 0, false, tabIds,
                [.. tabs.Select(t => new InstanceNpcs.Choice(unchecked((int)t.TabColour), t.Name))]),
            $"0x008c open Cadiro native Tattoo shop ({tabs.Count} tabs, {itemMap.Count} tattoos)");
    }

    static async Task ShowTattooCatalogSummaryAsync(Player player, AnimaSettings settings, IModContext mod, string? filter = null)
    {
        var stock = GetStock(player, settings);
        if (!string.IsNullOrWhiteSpace(filter))
            stock = stock.Where(s => s.Base.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

        uint gold = WorldOf(player).Gold;
        var p = PlayerOf(player);
        await p.Tell($"[Cadiro] Tattoo Emporium — Your Gold: {gold:N0} | Showing {Math.Min(stock.Count, 12)} of {stock.Count} (use /tattoos <filter> or /buy_tattoo <name>)");
        foreach (var (t, price) in stock.Take(12))
            await p.Tell($"  • {t.Name} — {price:N0} gold");
        if (stock.Count == 0)
            mod.Log($"[anima] Cadiro found 0 matching tattoos for filter '{filter ?? "*"}'");
    }

    static async Task BuyTattooAsync(Player player, string query, AnimaSettings settings, IModContext mod)
    {
        var stock = GetStock(player, settings);
        var match = stock.FirstOrDefault(s => s.Base.Name.Equals(query, StringComparison.OrdinalIgnoreCase));
        if (match.Base is null)
            match = stock.FirstOrDefault(s => s.Base.Name.Contains(query, StringComparison.OrdinalIgnoreCase));

        var p = PlayerOf(player);
        if (match.Base is null)
        {
            await p.Tell($"[Cadiro] No eligible Tattoo matched '{query}'. (DNT and Forbidden class tattoos are excluded.)");
            return;
        }

        var inv = ItemsOf(player);
        var world = WorldOf(player);
        if (world.Gold < match.Price)
        {
            await p.Tell($"[Cadiro] You need {match.Price:N0} gold for {match.Base.Name} (you have {world.Gold:N0}).");
            return;
        }

        var item = ItemCatalog.Create(match.Base) with { StackSize = 1, ItemLevel = 83 };
        var placed = FindFreeCellAndAdd(inv, ItemsFor(player), item);
        if (placed is null)
        {
            await p.Tell("[Cadiro] Not enough inventory space.");
            return;
        }

        await world.AddGoldAsync(-(long)match.Price, $"Cadiro tattoo purchase: {match.Base.Name}");
        await Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(PlayerInventories.MainInventory),
            inv.NextRevision(PlayerInventories.MainInventory), [], [placed]),
            $"Cadiro tattoo sold: {match.Base.Name}");
        await p.Tell($"[Cadiro] Pleasure doing business! Bought {match.Base.Name} for {match.Price:N0} gold.");
        mod.Log($"[anima] {player.Character.Name} bought {match.Base.Name} for {match.Price:N0} gold");
    }

    static InventoryItem? FindFreeCellAndAdd(PlayerInventories inv, ItemCatalog catalog, Item item)
    {
        var existing = inv.Items(PlayerInventories.MainInventory);
        var used = new bool[12, 5];
        foreach (var ex in existing)
        {
            var bt = catalog.ByHash(ex.Item.TypeHash);
            int w = bt?.Width ?? 1, h = bt?.Height ?? 1;
            for (int dx = 0; dx < w; dx++)
                for (int dy = 0; dy < h; dy++)
                    if (ex.X + dx < 12 && ex.Y + dy < 5)
                        used[ex.X + dx, ex.Y + dy] = true;
        }
        for (int x = 0; x < 12; x++)
            for (int y = 0; y < 5; y++)
                if (!used[x, y])
                    return inv.Add(PlayerInventories.MainInventory, (byte)x, (byte)y, item);
        return null;
    }

    public static void Clear() => AnimaCadiroIds.Clear();
}

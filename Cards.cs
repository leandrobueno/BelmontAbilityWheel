using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Il2CppInterop.Runtime;

namespace AbilityWheel;

internal static class Cards
{
    private static string _lastLogged = "";
    private static string _lastLoggedCards = "";
    private static string _lastLoggedWeapons = "";

    private static ItemsManager _itemsManager;
    private static readonly HashSet<string> _reloaded = new();

    // The inventory's item objects are loaded per room (AbstractLibrary.LoadOrGetElement uses
    // ResourceContext.Room), so one can be unloaded and destroyed while the inventory still lists
    // it. The game itself goes by item ID (saves, HasItemInInventory(string)), and its menus load
    // the item again (InventoryWeaponChecker.TrySetupSlot). So does this: a destroyed item, which
    // Unity reports as null, is looked up again by ID.
    internal static T Live<T>(ItemData item) where T : ItemData
    {
        if (item is null)
            return null;
        var typed = item.TryCast<T>();
        if (typed is null)
            return null;
        if (typed != null)   // Unity's check: false once destroyed
            return typed;

        string id = item.itemID;
        if (_itemsManager == null)
            _itemsManager = UnityEngine.Object.FindObjectOfType<ItemsManager>();
        var found = _itemsManager?.FindItem(id)?.TryCast<T>();
        if (_reloaded.Add(id ?? "?"))
            Plugin.Logger.LogInfo($"[cards] {id} was unloaded by the game, {(found != null ? "loaded it again" : "can't load it again")}");
        return found;
    }

    internal static List<SpellItemData> Owned(Inventory inventory) => OwnedOf<SpellItemData>(inventory);

    // The inventory's items of a type, as it lists them: some may be destroyed (see Live). Loading
    // every one of them again took 3 ms an item, in the middle of play after each room change, so
    // callers go by itemID (which a destroyed item still has) and call Live on the few they use.
    private static List<T> OwnedOf<T>(Inventory inventory) where T : ItemData
    {
        var result = new List<T>();
        var items = inventory.GetAllItemsOfTypeInInventory(Il2CppType.Of<T>());
        if (items == null)
            return result;
        foreach (var item in items)
        {
            var typed = item?.TryCast<T>();
            if (typed is not null && typed.itemID != null)
                result.Add(typed);
        }
        return result;
    }

    internal static T Find<T>(List<T> owned, string id) where T : ItemData
    {
        foreach (var item in owned)
        {
            if (string.Equals(item.itemID, id, StringComparison.OrdinalIgnoreCase))
                return Live<T>(item);
        }
        return null;
    }

    // What each of the 8 slots holds: a card, a weapon, or nothing (an empty slot, or an ID Rose
    // doesn't own). items has every slot's item; spells and weapons have it again by its type.
    internal static void Resolve(Inventory inventory, ItemData[] items, SpellItemData[] spells, WeaponItemData[] weapons)
    {
        var ownedCards = Owned(inventory);
        var ownedWeapons = OwnedWeapons(inventory);
        if (Plugin.AutoFillSlots.Value)
            AutoFill(ownedCards);

        var line = new StringBuilder("[slots]");
        for (int slot = 0; slot < items.Length; slot++)
        {
            string id = Plugin.Slots[slot].Value.Trim();
            spells[slot] = id.Length == 0 ? null : Find(ownedCards, id);
            weapons[slot] = id.Length == 0 || spells[slot] is not null ? null : Find(ownedWeapons, id);
            items[slot] = spells[slot] is not null ? spells[slot] : weapons[slot];

            if (slot % Wheel.PerWheel == 0)
                line.Append(slot == 0 ? " first wheel:" : "; second wheel:");
            line.Append($" {slot + 1}={(id.Length == 0 ? "empty" : id)}");
            if (id.Length > 0 && items[slot] is null)
                line.Append(" (not owned)");
        }

        // The config descriptions send players here for the IDs.
        string cards = $"[cards] owned: {string.Join(", ", ownedCards.Select(s => s.itemID))}";
        string arms = $"[weapons] owned: {string.Join(", ", ownedWeapons.Select(w => w.itemID))}";
        if (line.ToString() != _lastLogged)
        {
            _lastLogged = line.ToString();
            Plugin.Logger.LogInfo(_lastLogged);
        }
        if (cards != _lastLoggedCards)
        {
            _lastLoggedCards = cards;
            Plugin.Logger.LogInfo(cards);
        }
        if (arms != _lastLoggedWeapons)
        {
            _lastLoggedWeapons = arms;
            Plugin.Logger.LogInfo(arms);
        }
    }

    // Only the first wheel: the second stays out of the way until the player fills one of its slots.
    private static void AutoFill(List<SpellItemData> owned)
    {
        var used = new HashSet<string>(
            Plugin.Slots.Select(s => s.Value.Trim()).Where(id => id.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        for (int slot = 0; slot < Wheel.PerWheel; slot++)
        {
            var entry = Plugin.Slots[slot];
            if (entry.Value.Trim().Length > 0)
                continue;
            var card = owned.FirstOrDefault(s => !used.Contains(s.itemID));
            if (card == null)
                return;
            entry.Value = card.itemID;   // saves the config file
            used.Add(card.itemID);
            Plugin.Logger.LogInfo($"[cards] {entry.Definition.Key} was empty, filled with {card.itemID}");
        }
    }

    internal static List<WeaponItemData> OwnedWeapons(Inventory inventory) => OwnedOf<WeaponItemData>(inventory);

    internal static string DisplayName(ItemData item)
    {
        string id = item.itemID ?? item.name;
        var name = new StringBuilder();
        for (int i = 0; i < id.Length; i++)
        {
            if (i > 0 && char.IsUpper(id[i]) && !char.IsUpper(id[i - 1]))
                name.Append(' ');
            name.Append(id[i]);
        }
        return name.ToString();
    }

    internal static bool StaysEquipped(SpellItemData spell) =>
        spell != null && Plugin.StayEquipped.Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(id => string.Equals(id, spell.itemID, StringComparison.OrdinalIgnoreCase));

    // By ID: the same item can be two objects, one of them destroyed (see Live).
    internal static bool Same(ItemData a, ItemData b) =>
        a is not null && b is not null && (a.Pointer == b.Pointer || (a.itemID != null && a.itemID == b.itemID));
}

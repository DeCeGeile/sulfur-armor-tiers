using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.UI.Inventory;

namespace SulfurArmorTiers;

internal static class TinctureCompatibility
{
    internal const string WeaponTiersId = "pseudotim.sulfur.weapontiers";

    private static Func<ItemDefinition, bool> isTincture;
    private static readonly ConditionalWeakTable<InventoryItem, object> StacksToSave = new();

    internal static void Install(Harmony harmony, ManualLogSource log)
    {
        if (!Chainloader.PluginInfos.TryGetValue(WeaponTiersId, out var weaponTiers))
            return;

        var tincture = weaponTiers.Instance?.GetType().Assembly.GetType("SulfurWeaponTiers.SulfuriumTincture");
        var upgrade = tincture == null ? null :
            AccessTools.DeclaredMethod(tincture, "Upgrade", new[] { typeof(InventoryItem), typeof(InventoryItem) });
        var matches = tincture == null ? null :
            AccessTools.DeclaredMethod(tincture, "IsTincture", new[] { typeof(ItemDefinition) });
        if (upgrade?.ReturnType != typeof(bool) || matches?.ReturnType != typeof(bool)
            || !upgrade.IsStatic || !matches.IsStatic)
        {
            log.LogWarning("This version of Weapon Tiers has an unfamiliar tincture API. Armor rolls are available.");
            return;
        }

        // Keep the optional hooks separate so a Weapon Tiers update cannot disable armor rolls.
        var bridge = new Harmony(harmony.Id + ".tincture");
        try
        {
            isTincture = AccessTools.MethodDelegate<Func<ItemDefinition, bool>>(matches);

            bridge.Patch(upgrade, prefix: Patch(nameof(UpgradeArmor)));
            bridge.Patch(AccessTools.Method(typeof(InventoryItem), nameof(InventoryItem.OnEndDrag)),
                postfix: Patch(nameof(SaveAfterReturningStack)));
            bridge.Patch(AccessTools.Method(typeof(InventoryUI), nameof(InventoryUI.ItemDragStart)),
                postfix: AfterWeaponTiers(nameof(HighlightArmor)));
            bridge.Patch(AccessTools.PropertyGetter(typeof(ItemDefinition), nameof(ItemDefinition.LocalizedFlavor)),
                postfix: AfterWeaponTiers(nameof(DescribeTincture)));
            log.LogInfo("Sulfurium Tincture compatibility enabled.");
        }
        catch (Exception exception)
        {
            bridge.UnpatchSelf();
            isTincture = null;
            log.LogWarning($"Sulfurium Tincture compatibility could not start. Armor rolls are available. {exception}");
        }
    }

    internal static void Uninstall(Harmony harmony)
    {
        if (isTincture != null)
            new Harmony(harmony.Id + ".tincture").UnpatchSelf();
        isTincture = null;
    }

    private static HarmonyMethod Patch(string name) =>
        new HarmonyMethod(typeof(TinctureCompatibility), name);

    private static HarmonyMethod AfterWeaponTiers(string name) =>
        new HarmonyMethod(typeof(TinctureCompatibility), name) { after = new[] { WeaponTiersId } };

    private static bool UpgradeArmor(InventoryItem __0, InventoryItem __1, ref bool __result)
    {
        var bottle = __0;
        var armor = __1;
        if (armor == null || !ArmorQuality.Supports(armor.itemDefinition))
            return true;

        __result = false;
        if (bottle == null || bottle.quantity <= 0 || !bottle.OwnedByPlayer || !armor.OwnedByPlayer
            || !isTincture(bottle.itemDefinition) || !ArmorQuality.TryUpgrade(armor))
            return false;

        bottle.itemDefinition.PlayUseSound();
        if (bottle.quantity > 1)
        {
            // Returning false makes Weapon Tiers put the remaining stack back in its origin.
            // Save after that move, when the stack is registered in an inventory again.
            bottle.quantity--;
            StacksToSave.GetValue(bottle, _ => new object());
        }
        else
        {
            bottle.GetConsumedByExternalFactor(armor.gameObject);
            __result = true;
        }

        return false;
    }

    private static void SaveAfterReturningStack(InventoryItem __instance)
    {
        if (!StacksToSave.Remove(__instance))
            return;

        var game = StaticInstance<GameManager>.Instance;
        game.SaveInventoryData();
        game.SaveStashData();
        SulfurSaveState.WriteActiveToDisk();
    }

    private static void HighlightArmor(InventoryUI __instance, InventoryItem item, List<InventoryItem> ___wigglingItems)
    {
        if (!item.OwnedByPlayer || !isTincture(item.itemDefinition))
            return;

        foreach (var target in __instance.bagSpaceItemGrid.GetArmorItems())
            Highlight(target, ___wigglingItems);

        foreach (var target in __instance.paperdoll.GetEquippedArmorItems())
            Highlight(target, ___wigglingItems);
    }

    private static void Highlight(InventoryItem target, List<InventoryItem> wiggling)
    {
        if (target != null && target.OwnedByPlayer && ArmorQuality.Supports(target.itemDefinition)
            && ArmorQuality.Read(target.stats) < TierRules.Highest && !wiggling.Contains(target))
        {
            target.SetWiggle(true);
            wiggling.Add(target);
        }
    }

    private static void DescribeTincture(ItemDefinition __instance, ref string __result)
    {
        if (isTincture(__instance))
            __result = "Pour onto a weapon or armor piece to raise it by one tier.";
    }
}

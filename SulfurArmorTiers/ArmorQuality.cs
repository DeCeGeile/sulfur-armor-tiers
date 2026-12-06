using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.CharacterStats;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;

namespace SulfurArmorTiers;

internal static class ArmorQuality
{
    // Vanilla ignores None entries on load. Weapon Tiers uses a different range in the same array.
    private const int SaveMarker = 537400;
    private const uint ModifierSource = 0x41524D52;
    private static readonly ConditionalWeakTable<ItemStats, TierState> States = new();

    private sealed class TierState
    {
        internal int Tier;
    }

    internal static bool Supports(ItemDefinition item) =>
        item != null && item.IsArmor && item.HasDurability && item.maxDurability > 0;

    internal static int Read(ItemStats stats) =>
        stats != null && States.TryGetValue(stats, out var state) ? state.Tier : 0;

    internal static int ReadSaved(ItemAttributeCollectionData data)
    {
        var marker = data?.itemAttributes?.FirstOrDefault(IsMarker);
        return marker == null ? 0 : (int)marker.value.BaseValue - SaveMarker;
    }

    private static bool IsMarker(ItemAttributeData entry)
    {
        if (entry?.id != ItemAttributes.None || entry.value == null)
            return false;

        float value = entry.value.BaseValue;
        return value >= SaveMarker + 1 && value <= SaveMarker + TierRules.Highest && value == (int)value;
    }

    private static void WriteSaved(ItemAttributeCollectionData data, int tier)
    {
        if (tier <= 0)
            return;

        var marker = new ItemAttributeData(ItemAttributes.None, new CharacterStat(SaveMarker + tier));
        data.itemAttributes = (data.itemAttributes ?? Array.Empty<ItemAttributeData>())
            .Where(entry => !IsMarker(entry))
            .Append(marker)
            .ToArray();
    }

    internal static InventoryData CreateFreshData(ItemDefinition item, int tier)
    {
        var attributes = new ItemAttributeCollectionData();
        WriteSaved(attributes, tier);
        // Leaving current durability absent lets the game roll condition against the tiered maximum.
        return new InventoryData(item.id, 0, 0, 1, 0, CaliberTypes.None, attributes,
            Array.Empty<ItemId>(), Array.Empty<ItemId>(), 0, item.inventorySize.x, item.inventorySize.y);
    }

    private static void Apply(ItemStats stats, TierState state, int tier)
    {
        if (state.Tier == tier)
            return;

        var maxDurability = stats.itemAttributes[(int)ItemAttributes.MaxDurability];
        maxDurability.RemoveAllModifiersFromSource(ModifierSource);
        float bonus = TierRules.DurabilityBonus(tier);
        if (bonus != 0f)
            maxDurability.AddModifier(new StatModifier(bonus, StatModType.PercentMult, ModifierSource));

        state.Tier = tier;
    }

    internal static bool TryUpgrade(InventoryItem target)
    {
        var stats = target.stats;
        if (stats == null || !States.TryGetValue(stats, out var state) || state.Tier >= TierRules.Highest)
            return false;

        int previousMax = target.DurabilityMax;
        float oldDurability = stats.GetAttribute(ItemAttributes.Durability);
        int previousTier = state.Tier;
        Apply(stats, state, previousTier + 1);

        float newDurability = TierRules.PreserveCondition(oldDurability, previousMax, target.DurabilityMax);
        stats.SetAttributeBaseValue(ItemAttributes.Durability, newDurability);
        target.OnDurabilityChange(newDurability, oldDurability);
        EquippedArmorBonuses.Refresh(target, previousTier);
        return true;
    }

    [HarmonyPatch(typeof(ItemStats), nameof(ItemStats.SetBaseAttributes), typeof(ItemDefinition))]
    private static class TrackArmor
    {
        private static void Postfix(ItemStats __instance, ItemDefinition itemDefinition)
        {
            if (itemDefinition == null)
                return;

            States.Remove(__instance);
            if (Supports(itemDefinition))
                States.Add(__instance, new TierState());
        }
    }

    [HarmonyPatch(typeof(ItemStats), nameof(ItemStats.LoadAttributesFromData))]
    private static class ReadArmorTier
    {
        private static void Postfix(ItemStats __instance, ItemAttributeCollectionData data)
        {
            if (States.TryGetValue(__instance, out var state))
                Apply(__instance, state, ReadSaved(data));
        }
    }

    [HarmonyPatch(typeof(ItemStats), nameof(ItemStats.SerializedAttributeData))]
    private static class WriteArmorTier
    {
        private static void Postfix(ItemStats __instance, ItemAttributeCollectionData __result)
        {
            WriteSaved(__result, Read(__instance));
        }
    }
}

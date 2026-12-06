using System;
using System.Collections.Generic;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.CharacterStats;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;

namespace SulfurArmorTiers;

internal static class EquippedArmorBonuses
{
    // The low byte is outside the game's GlobalId.Types, so unequipping gear cannot remove this source.
    private const uint HolyJumpSource = 0x4152FFFF;
    private const EntityAttributes MaxHealth = EntityAttributes.Stat_MaxHealth;
    private const EntityAttributes CurrentHealth = EntityAttributes.Status_CurrentHealth;

    internal static void Refresh(InventoryItem item, int previousTier)
    {
        var paperdollSlot = item.paperdollSlot;
        if (paperdollSlot == null || item.IsBroken)
            return;

        var game = StaticInstance<GameManager>.Instance;
        var slot = paperdollSlot.exactSlot;
        if (game == null || game.EquipmentManager?.GetItemAtSlot(slot) != item)
            return;

        var stats = game.PlayerUnit.Stats;
        ReplaceTierModifiers(stats, item, item.itemDefinition.id.AsGlobalId((byte)slot), previousTier);
        UpdateHolyJump(stats, game.EquipmentManager, slot, item);
        StaticInstance<UIManager>.Instance?.InventoryUI?.InfoTab?.UpdateAttributes();
    }

    private static void ReplaceTierModifiers(EntityStats stats, InventoryItem item, uint sourceId, int previousTier)
    {
        int tier = ArmorQuality.Read(item.stats);
        if (tier == previousTier || item.itemDefinition.modifiersOnEquipNew == null)
            return;

        var replacements = new HashSet<StatModifier>();
        float oldMaxHealth = 0f;
        float oldHealth = 0f;
        foreach (var modifier in item.itemDefinition.modifiersOnEquipNew)
        {
            if (modifier == null)
                continue;

            float before = ArmorStatRules.ValueForTier(modifier, previousTier);
            float after = ArmorStatRules.ValueForTier(modifier, tier);
            if (before == after)
                continue;

            var stat = stats.entityAttributes[(int)modifier.attribute];
            var existing = stat?.statModifiers.FindLast(candidate => candidate.SourceId == sourceId &&
                candidate.Type == modifier.modType && candidate.Order == (int)modifier.modType &&
                candidate.Value == before && !replacements.Contains(candidate));
            if (existing == null)
                continue;

            if (modifier.attribute == MaxHealth && oldMaxHealth == 0f)
            {
                oldMaxHealth = stat.Value;
                oldHealth = stats.GetStatus(CurrentHealth);
            }

            // Retaining the native source and order preserves stacking and the game's equip cleanup.
            stat.RemoveModifier(existing);
            var replacement = new StatModifier(after, existing.Type, existing.Order, sourceId);
            stat.AddModifier(replacement);
            replacements.Add(replacement);
        }

        if (oldMaxHealth > 0f)
            stats.SetStatus(CurrentHealth, oldHealth / oldMaxHealth * stats.GetAttribute(MaxHealth));
    }

    private static void UpdateHolyJump(EntityStats stats, EquipmentManager equipment, InventorySlot changingSlot,
        InventoryItem activeItem)
    {
        // Break and repair callbacks run before durability is written. Trust the event for the slot
        // that's changing and check the current durability of the other slots.
        bool grantsJump = IsHolyJumpItem(activeItem);
        if (!grantsJump)
        {
            foreach (var entry in equipment.EquippedItems)
            {
                if (entry.Key != changingSlot && IsHolyJumpItem(entry.Value) && !entry.Value.IsBroken)
                {
                    grantsJump = true;
                    break;
                }
            }
        }

        stats.RemoveModifier(EntityAttributes.Stat_ExtraJumps, HolyJumpSource);
        if (grantsJump)
            stats.AddModifier(EntityAttributes.Stat_ExtraJumps, new StatModifier(1f, StatModType.Flat, HolyJumpSource));
    }

    private static bool IsHolyJumpItem(InventoryItem item) =>
        item != null && ArmorStatRules.GrantsHolyJump(item.itemDefinition, ArmorQuality.Read(item.stats));

    private static InventoryItem FindEquippedArmor(EntityStats stats, List<ModifierContainer> modifiers,
        uint sourceId, out EquipmentManager equipment, out InventorySlot slot)
    {
        equipment = null;
        var id = new GlobalId { fullUniqueId = sourceId };
        slot = (InventorySlot)id.unique;
        if (id.type != GlobalId.Types.Item ||
            slot is not (InventorySlot.Head or InventorySlot.Torso or InventorySlot.LeftFoot or InventorySlot.RightFoot))
            return null;

        var game = StaticInstance<GameManager>.Instance;
        if (game == null || game.PlayerUnit?.Stats != stats)
            return null;

        equipment = game.EquipmentManager;
        var item = equipment?.GetItemAtSlot(slot);
        if (item == null || !ArmorQuality.Supports(item.itemDefinition) || item.itemDefinition.id != id.GetItemId()
            || !ReferenceEquals(modifiers, item.itemDefinition.modifiersOnEquipNew))
            return null;

        return item;
    }

    [HarmonyPatch(typeof(EntityStats), nameof(EntityStats.AddModifiersFromList))]
    private static class AddArmor
    {
        private static void Postfix(EntityStats __instance, List<ModifierContainer> modifiersList, uint sourceId)
        {
            var item = FindEquippedArmor(__instance, modifiersList, sourceId, out var equipment, out var slot);
            if (item == null)
                return;

            ReplaceTierModifiers(__instance, item, sourceId, previousTier: 0);
            UpdateHolyJump(__instance, equipment, slot, item);
        }
    }

    [HarmonyPatch(typeof(EntityStats), nameof(EntityStats.RemoveModifiersFromList))]
    private static class RemoveArmor
    {
        private static void Postfix(EntityStats __instance, List<ModifierContainer> modifiersList, uint sourceId)
        {
            if (FindEquippedArmor(__instance, modifiersList, sourceId, out var equipment, out var slot) != null)
                UpdateHolyJump(__instance, equipment, slot, activeItem: null);
        }
    }
}

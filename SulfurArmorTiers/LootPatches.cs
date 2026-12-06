using System;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;
using TMPro;
using UnityEngine;
using ItemDescription = PerfectRandom.Sulfur.Core.UI.ItemDescription.ItemDescription;

namespace SulfurArmorTiers;

internal static class LootPatches
{
    internal static double[] Weights;

    [HarmonyPatch(typeof(Pickup), nameof(Pickup.SetupAndSpawn))]
    private static class PickupQuality
    {
        private static readonly Action<Pickup, InventoryData> SetData =
            AccessTools.MethodDelegate<Action<Pickup, InventoryData>>(
                AccessTools.PropertySetter(typeof(Pickup), nameof(Pickup.inventoryData)));

        private static void Postfix(Pickup __instance, ItemDefinition item, InventoryData _inventoryData)
        {
            int tier = 0;
            if (ArmorQuality.Supports(item))
            {
                tier = ArmorQuality.ReadSaved(_inventoryData?.attributes);
                if (_inventoryData == null)
                {
                    tier = TierRules.Roll(UnityEngine.Random.value, Weights);
                    if (tier > 0)
                        SetData(__instance, ArmorQuality.CreateFreshData(item, tier));
                }
            }

            RarityLabel.Apply(__instance.itemText, tier);
        }
    }

    [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.Setup), typeof(Vector2),
        typeof(ItemDefinition), typeof(ItemGrid), typeof(int), typeof(int), typeof(InventoryData), typeof(bool))]
    private static class ShopQuality
    {
        [HarmonyBefore("local.sulfur.unifiedinventory")]
        private static void Prefix(ItemDefinition item, ItemGrid containingGrid, ref InventoryData attachedData)
        {
            if (attachedData != null || containingGrid == null || containingGrid.gridType != GridType.Store
                || !ArmorQuality.Supports(item))
                return;

            int tier = TierRules.Roll(UnityEngine.Random.value, Weights);
            if (tier > 0)
                attachedData = ArmorQuality.CreateFreshData(item, tier);
        }
    }

    [HarmonyPatch(typeof(InventoryItem), nameof(InventoryItem.PriceBase), MethodType.Getter)]
    private static class ArmorPrice
    {
        private static void Postfix(InventoryItem __instance, ref int __result)
        {
            __result = TierRules.ScalePrice(__result, ArmorQuality.Read(__instance.stats));
        }
    }

    [HarmonyPatch(typeof(ItemDescription), nameof(ItemDescription.Setup), typeof(InventoryItem))]
    private static class ArmorTooltip
    {
        private static void Postfix(InventoryItem inventoryItem, TextMeshProUGUI ___titleTextFull)
        {
            RarityLabel.Apply(___titleTextFull, ArmorQuality.Read(inventoryItem.stats));
        }
    }

    [HarmonyPatch(typeof(ItemDescription), "GetValueAsStringDependingOnModType", typeof(ModifierContainer), typeof(EntityAttribute))]
    private static class ArmorStatTooltip
    {
        private static void Prefix(ref ModifierContainer modifierContainer, EntityAttribute entAttrAsset,
            InventoryItem ___inventoryRepresentation)
        {
            int tier = ArmorQuality.Read(___inventoryRepresentation?.stats);
            if (tier == 0 || ___inventoryRepresentation.itemDefinition.modifiersOnEquipNew?.Contains(modifierContainer) != true)
                return;

            float value = ArmorStatRules.ValueForTier(modifierContainer, tier, entAttrAsset);
            if (value != modifierContainer.value)
            {
                modifierContainer = new ModifierContainer
                {
                    attribute = modifierContainer.attribute,
                    modType = modifierContainer.modType,
                    value = value,
                    disableEffectActivation = modifierContainer.disableEffectActivation,
                    applyItemDefinitionValue = modifierContainer.applyItemDefinitionValue
                };
            }
        }
    }


    [HarmonyPatch(typeof(ItemDescription), "AddDurability")]
    private static class ArmorDurabilityTooltip
    {
        private delegate void AddDescriptionLine(ItemDescription description, string text, ref int childIndex);

        private static readonly AddDescriptionLine AddLine = AccessTools.MethodDelegate<AddDescriptionLine>(
            AccessTools.DeclaredMethod(typeof(ItemDescription), "AddDescriptionText"));

        private static void Postfix(ItemDescription __instance, InventoryItem item, ref int childIndex)
        {
            int tier = ArmorQuality.Read(item.stats);
            if (tier > 0)
            {
                AddLine(__instance, $"+{TierRules.DurabilityBonus(tier):0%} max durability", ref childIndex);

                if (ArmorStatRules.GrantsHolyJump(item.itemDefinition, tier))
                    AddLine(__instance, "Holy bonus +1 extra jump (shared cap of +1)", ref childIndex);
            }
        }
    }
}

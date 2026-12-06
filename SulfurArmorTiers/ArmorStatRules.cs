using System;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.CharacterStats;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Stats;

namespace SulfurArmorTiers;

internal static class ArmorStatRules
{
    private enum ScaleMode
    {
        None,
        Continuous,
        FlatPoints,
        Combat,
        ResistancePenalty
    }

    internal static float ValueForTier(ModifierContainer modifier, int tier, EntityAttribute attribute = null)
    {
        float original = modifier.value;
        if (tier == 0 || original == 0f || float.IsNaN(original) || float.IsInfinity(original))
            return original;

        var mode = GetScaleMode(modifier.attribute);
        if (mode == ScaleMode.None || (mode == ScaleMode.ResistancePenalty && original > 0f))
            return original;

        attribute ??= modifier.attribute.GetAsset();
        if (attribute != null && attribute.isBooleanAttribute)
            return original;

        float scale = TierRules.EquipmentBonus(tier);
        if (mode == ScaleMode.Continuous)
            return original + Math.Abs(original) * scale;

        bool percentage = modifier.modType is StatModType.PercentAdd or StatModType.PercentMult ||
            (attribute != null && attribute.isPercentageAttribute);
        // Use display units so 0.15 is 15 percentage points during rounding.
        decimal displayScale = percentage ? 100m : 1m;
        decimal magnitude = (decimal)Math.Abs(original) * displayScale;
        decimal improvement = magnitude * (decimal)scale;
        bool floorImprovement = (!percentage && mode is ScaleMode.FlatPoints or ScaleMode.ResistancePenalty) ||
            magnitude == decimal.Truncate(magnitude);

        if (floorImprovement)
            improvement = decimal.Floor(improvement);

        return original + (float)(improvement / displayScale);
    }

    internal static bool GrantsHolyJump(ItemDefinition item, int tier)
    {
        if (tier != TierRules.Highest || item.modifiersOnEquipNew == null)
            return false;

        float extraJumps = 0f;
        foreach (var modifier in item.modifiersOnEquipNew)
        {
            if (modifier?.attribute == EntityAttributes.Stat_ExtraJumps && modifier.modType == StatModType.Flat)
                extraJumps += modifier.value;
        }

        return extraJumps >= 1f;
    }

    private static ScaleMode GetScaleMode(EntityAttributes attribute) => attribute switch
    {
        EntityAttributes.Resistance_Armor or
        EntityAttributes.Stat_MovementSpeed or
        EntityAttributes.Stat_SprintBonus or
        EntityAttributes.Stat_CrouchSpeed or
        EntityAttributes.Stat_SwimSpeed or
        EntityAttributes.Stat_JumpPower or
        EntityAttributes.Stat_JumpDuration or
        EntityAttributes.Stat_CoyoteTime or
        EntityAttributes.Stat_AimMovingBonus or
        EntityAttributes.Stat_DetectionDistance => ScaleMode.Continuous,

        EntityAttributes.Stat_Charisma or
        EntityAttributes.Stat_HealthRegen or
        EntityAttributes.Stat_MaxHealth or
        EntityAttributes.Stat_LuckGain or
        EntityAttributes.Stat_LungCapacity or
        EntityAttributes.Stat_Oxygen or
        EntityAttributes.Stat_BonusXP => ScaleMode.FlatPoints,

        EntityAttributes.ExtraDamage_AssaultRifle or
        EntityAttributes.ExtraDamage_Automatic or
        EntityAttributes.ExtraDamage_Earth or
        EntityAttributes.ExtraDamage_Electric or
        EntityAttributes.ExtraDamage_Fire or
        EntityAttributes.ExtraDamage_Frost or
        EntityAttributes.ExtraDamage_Holy or
        EntityAttributes.ExtraDamage_LMG or
        EntityAttributes.ExtraDamage_Melee or
        EntityAttributes.ExtraDamage_Pistol or
        EntityAttributes.ExtraDamage_Poison or
        EntityAttributes.ExtraDamage_Revolver or
        EntityAttributes.ExtraDamage_Rifle or
        EntityAttributes.ExtraDamage_Shadow or
        EntityAttributes.ExtraDamage_Shotgun or
        EntityAttributes.ExtraDamage_SMG or
        EntityAttributes.ExtraDamage_Sniper or
        EntityAttributes.ExtraDamage_EnergyCells or
        EntityAttributes.Stat_MeleeDamage or
        EntityAttributes.Stat_GlobalDamageMultiplier or
        EntityAttributes.Stat_JumpShotDamage or
        EntityAttributes.Stat_CritChance or
        EntityAttributes.Stat_CritChanceADS or
        EntityAttributes.Stat_Lifesteal or
        EntityAttributes.Stat_Thorns => ScaleMode.Combat,

        EntityAttributes.Resistance_Charm or
        EntityAttributes.Resistance_Earth or
        EntityAttributes.Resistance_Electric or
        EntityAttributes.Resistance_Explosive or
        EntityAttributes.Resistance_Fire or
        EntityAttributes.Resistance_Frost or
        EntityAttributes.Resistance_Holy or
        EntityAttributes.Resistance_Poison or
        EntityAttributes.Resistance_Punish or
        EntityAttributes.Resistance_Shadow or
        EntityAttributes.Resistance_Petrified or
        EntityAttributes.Resistance_Bleed => ScaleMode.ResistancePenalty,

        _ => ScaleMode.None
    };
}

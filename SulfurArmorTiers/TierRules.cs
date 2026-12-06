using System;
using System.Globalization;

namespace SulfurArmorTiers;

internal static class TierRules
{
    internal const int Highest = 4;
    internal const string DefaultWeights = "70,20,7,2.5,0.5";

    private static readonly float[] DurabilityBonuses = { 0f, 0.10f, 0.20f, 0.35f, 0.50f };
    private static readonly float[] EquipmentBonuses = { 0f, 0.10f, 0.15f, 0.20f, 0.25f };

    internal static float DurabilityBonus(int tier) => DurabilityBonuses[tier];
    internal static float EquipmentBonus(int tier) => EquipmentBonuses[tier];

    internal static int ScalePrice(int price, int tier)
    {
        if (price <= 0 || tier == 0)
            return price;

        decimal scaledPrice = Math.Ceiling(price * (1m + tier * 0.10m));
        return (int)Math.Min(scaledPrice, int.MaxValue);
    }

    internal static float PreserveCondition(float durability, int previousMax, int nextMax)
    {
        return Math.Clamp(durability / previousMax, 0f, 1f) * nextMax;
    }

    internal static bool TryParseWeights(string input, out double[] weights)
    {
        var values = input.Split(',');
        weights = new double[Highest + 1];
        if (values.Length != weights.Length)
            return false;

        double total = 0;
        for (int tier = 0; tier < weights.Length; tier++)
        {
            if (!double.TryParse(values[tier], NumberStyles.Float, CultureInfo.InvariantCulture, out double weight)
                || double.IsNaN(weight) || double.IsInfinity(weight) || weight < 0)
                return false;

            weights[tier] = weight;
            total += weight;
        }

        return total > 0 && !double.IsInfinity(total);
    }

    internal static int Roll(double sample, double[] weights)
    {
        double total = 0;
        for (int tier = 0; tier < weights.Length; tier++)
            total += weights[tier];

        double remaining = sample * total;
        int lastPossibleTier = 0;
        for (int tier = 0; tier < weights.Length; tier++)
        {
            if (weights[tier] == 0)
                continue;

            lastPossibleTier = tier;
            remaining -= weights[tier];
            if (remaining < 0)
                return tier;
        }

        return lastPossibleTier;
    }
}

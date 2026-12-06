using System;
using BepInEx;
using HarmonyLib;

namespace SulfurArmorTiers;

[BepInPlugin(Id, "SULFUR Armor Tiers", "0.3.0")]
[BepInDependency(TinctureCompatibility.WeaponTiersId, BepInDependency.DependencyFlags.SoftDependency)]
[BepInProcess("Sulfur.exe")]
public sealed class ArmorTiersPlugin : BaseUnityPlugin
{
    internal const string Id = "local.sulfur.armortiers";
    private Harmony harmony;

    private void Awake()
    {
        var weights = Config.Bind("Drops", "Weights", TierRules.DefaultWeights,
            "Relative weights for Standard, Blessed, Hallowed, Sacred, and Holy, in that order.");
        if (!TierRules.TryParseWeights(weights.Value, out var parsedWeights))
        {
            Logger.LogWarning("Invalid armor tier weights. Using defaults for this run.");
            TierRules.TryParseWeights(TierRules.DefaultWeights, out parsedWeights);
        }

        LootPatches.Weights = parsedWeights;
        harmony = new Harmony(Id);
        try
        {
            harmony.PatchAll(typeof(ArmorTiersPlugin).Assembly);
        }
        catch (Exception exception)
        {
            harmony.UnpatchSelf();
            Logger.LogError(exception);
            return;
        }

        TinctureCompatibility.Install(harmony, Logger);
        Logger.LogInfo("Armor tiers loaded.");
    }

    private void OnDestroy()
    {
        if (harmony != null)
        {
            TinctureCompatibility.Uninstall(harmony);
            harmony.UnpatchSelf();
        }
    }
}

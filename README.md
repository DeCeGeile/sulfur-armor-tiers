# SULFUR Armor Tiers

A BepInEx 5 mod for the roguelike extraction FPS **SULFUR**. Newly generated headwear, body armor, and footwear can roll a tier in loose loot, chests, and fresh shop stock. Tiers boost maximum durability and eligible equipment stats. Colored tier labels appear in item tooltips and on ground pickups.

## Requirements

- **SULFUR on Steam for Windows** and **BepInEx 5 for Unity Mono (x64)**. The [SULFUR BepInEx pack](https://thunderstore.io/c/sulfur/p/BepInEx/BepInExPack) includes HarmonyX.
- **Optional** [Weapon Tiers 1.2.0](https://thunderstore.io/c/sulfur/p/Pseudonym_Tim/Weapon_Tiers/v/1.2.0/) adds Sulfurium Tincture. With both mods installed, a tincture can upgrade armor by one tier.
- **Build only** A .NET SDK and your local SULFUR and BepInEx files. The project was built with the .NET 10 SDK and targets `netstandard2.1`.

## Installation

1. Install BepInEx 5 and start SULFUR once to check that the loader runs.
2. Get `SulfurArmorTiers.dll` by following [Build from source](#build-from-source).
3. Copy the DLL into `BepInEx/plugins/SulfurArmorTiers/` in your SULFUR installation. If you use a mod manager, use the same path inside the active profile and choose the manager's modded launch option.
4. Launch the game. `BepInEx/LogOutput.log` should contain `Armor tiers loaded.` If Weapon Tiers is active, look for `Sulfurium Tincture compatibility enabled.`

## Tiers and stats

| Tier | Default chance | Equipment stat scaling | Max durability | Base price |
| --- | ---: | ---: | ---: | ---: |
| Standard | 70% | 0% | 0% | 0% |
| Blessed | 20% | 10% | +10% | +10% |
| Hallowed | 7% | 15% | +20% | +20% |
| Sacred | 2.5% | 20% | +35% | +30% |
| Holy | 0.5% | 25% | +50% | +40% |

The equipment curve increases existing bonuses such as Armor, move speed, jump power, Charisma, damage, and crit chance. It also reduces eligible penalties. For example, Hallowed changes +15 Charisma to +17, +35% damage to +40%, and −10% move speed to −8.5%.

Flat perks such as Charisma and whole-percent combat bonuses round their *improvement* down in points. Armor protection and movement perks can scale fractionally. Elemental resistance scaling applies to penalties only. On/off effects use their original game behavior.

Holy pieces that already grant an extra jump qualify for one shared bonus jump across the equipped set. The tooltip shows the resulting stat values and lists the Holy jump bonus separately.

### Sulfurium Tincture

With Weapon Tiers installed, drag a Sulfurium Tincture onto your own armor in the backpack or equipment slots. It raises the piece by one tier and preserves its percentage condition. Holy is the cap. A successful armor upgrade takes one bottle from an Inventory Redux stack.

### Configuration and saves

The first launch creates `BepInEx/config/local.sulfur.armortiers.cfg`. Set `Weights` under `[Drops]` to five comma-separated relative weights in Standard-to-Holy order. Restart the game after changing them.

A tier is saved with each armor piece and follows it through equipping, stashing, selling, and dropping. Armor without a saved tier starts at Standard. Existing tiered armor picks up updated bonuses when loaded. Keep the plugin installed when loading and saving a run whose armor tiers you want to retain.

## Build from source

From the repository root, run the Release build in PowerShell.

```powershell
dotnet build .\SulfurArmorTiers\SulfurArmorTiers.csproj -c Release
```

The project defaults to the standard Steam library. For a different library, pass the path to the folder containing `Sulfur.exe`.

```powershell
dotnet build .\SulfurArmorTiers\SulfurArmorTiers.csproj -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\SULFUR"
```

Set `-p:BepInExDir="...\BepInEx"` if BepInEx is in a separate profile. The build uses references from `Sulfur_Data/Managed` and `BepInEx/core`, and copies the finished plugin to `latest/SulfurArmorTiers.dll`.

## Source map

- [ArmorStatRules.cs](SulfurArmorTiers/ArmorStatRules.cs) defines which armor stats scale, how they round, and which Holy pieces qualify for an extra jump.
- [TierRules.cs](SulfurArmorTiers/TierRules.cs) defines the tier curves and default roll weights.
- [EquippedArmorBonuses.cs](SulfurArmorTiers/EquippedArmorBonuses.cs) applies the stats and shared jump bonus as gear is equipped, repaired, broken, or upgraded.
- [TinctureCompatibility.cs](SulfurArmorTiers/TinctureCompatibility.cs) connects the armor upgrade to Weapon Tiers.

# Fire Improvements Mod

A MelonLoader mod for **The Long Dark** that makes fires more powerful and configurable.

![Mod Settings](screenshot.png)

All settings are adjustable in-game via the **Mod Settings** menu (no restart required; the burn duration multiplier applies after reloading a save or changing location).

## Features

| Setting | Default | Range | Description |
|---|---|---|---|
| Burn Duration Multiplier | ×1.5 | ×1.0 – ×3.0 | Multiplies how long all fuel burns (firewood, coal, cedar logs, etc.) |
| Max Fire Duration | 24 h | 0 – 200 h | Maximum possible burn time before a fire dies out (0 = vanilla, 12 h) |
| Wind Resistance | 50 % | 0 – 100 % | Chance that a fire survives a gust of wind; rolled once per gust (100 % = wind never blows it out) |
| Fire Start Bonus | +10 % | 0 – 50 % | Flat bonus added to fire-start success probability |
| Indoor Warmth Bonus | +3 °C | 0 – 15 °C | Added to the air temperature indoors while near a burning fire |
| Outdoor Warmth Bonus | +2 °C | 0 – 10 °C | Added to the air temperature outdoors while near a burning fire |

## Requirements

- [The Long Dark](https://store.steampowered.com/app/305620/) (built against v2.61)
- [MelonLoader](https://github.com/LavaGang/MelonLoader) v0.7.2+
- [ModSettings](https://github.com/DigitalzombieTLD/ModSettings) 

## Installation

1. Download `FireImprovementsMod.dll` from the [latest release](../../releases/latest).
2. Place it in `<The Long Dark>\Mods\`.
3. Launch the game — the mod loads automatically via MelonLoader.

## Building from Source

```
dotnet build FireImprovementsMod.csproj --configuration Release
```

Requires the game path `E:\games\TheLongDark` (or edit `<GameDir>` in the `.csproj`).  
The DLL is automatically copied to `Mods\` after a successful build.

## How It Works

- **Burn duration** — patches `GearItem.Awake` to multiply `FuelSourceItem.m_BurnDurationHours` on every item instance.
- **Max fire duration** — sets `FireManager.m_MaxDurationHoursOfFire` after every scene load.
- **Wind resistance** — postfix-patches `Fire.FireShouldBlowOutFromWind` (called by the game every frame) and rolls once per fire per gust.
- **Fire start bonus** — postfix-patches `FireManager.CalculateFireStartSuccess`, clamps result to [0, 100].
- **Warmth bonuses** — postfix-patches `Weather.CalculateCurrentTemperature` and adds the bonus when the player is in range of a burning fire.

## Notes

- The trader counts fuel by burn hours, so the burn duration multiplier also lowers the amount of fuel needed for trades.

## Languages

Fully localised in all 15 game languages: English, French, German, Spanish, Brazilian Portuguese, Polish, Czech, Russian, Turkish, Italian, Dutch, Japanese, Korean, Simplified Chinese, Traditional Chinese.

## License

MIT

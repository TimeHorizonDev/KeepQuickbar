# KeepQuickbar

Valheim's death penalty settings can keep your equipped items when you die. That helps if you were holding your weapon and wearing your armor, but if you had nothing equipped (you were swimming, sitting at a fire, or had just swapped gear), you still lose everything and have to run back to your tombstone with empty hands.

This mod extends that same world setting to your whole quickbar, providing a more consistent experience. When the world keeps equipped items, everything in the quickbar (the top row of your inventory, the slots bound to keys 1-8) also stays with you, in the same slots. The rest of your inventory goes to your tombstone as usual.

## Features

- **Keeps the quickbar on death.** Items in the top inventory row stay in their slots instead of going to your tombstone.
- **Follows the world's death penalty.** By default the quickbar is only kept on worlds that already keep equipped items (the vanilla `DeathKeepEquip` world key, set by the Casual and Very Easy death penalty).
- **Equipped items work as in vanilla.** Equipped items anywhere in your inventory are kept by the game as usual; this mod only adds the quickbar items that aren't equipped.
- **Item-deleting penalties.** If the world deletes items on death as well as keeping equipped items, quickbar items are kept, not deleted.
- **No empty tombstones.** If everything you carried was equipped or in your quickbar, nothing is left to drop and no tombstone stays behind.

## Installation

- **Mod manager (recommended):** install with Gale or r2modman. BepInExPack Valheim is required.
- **Manual:** install BepInExPack Valheim, then copy `KeepQuickbar.dll` into `BepInEx/plugins`.
- **Server (optional):** install it on the dedicated server too if you want the server to control the settings. See [Server setup](#server-setup).

## Configuration

The config file is `BepInEx/config/TimeHorizon.KeepQuickbar.cfg`, created on first launch. Settings are in the `[General]` section and can be changed in game with a configuration manager; changes apply immediately.

| Setting | Default | Synced | Description |
| --- | --- | --- | --- |
| `Lock Configuration` | `true` | Server controls it | Set on the server. When on, the server's values are enforced and only server admins can change them. When off, players can change the synced settings in game and the change applies to everyone on the server. |
| `Keep Quickbar On Death` | `true` | Yes | When on, items in your quickbar stay in their slots when you die instead of going to your tombstone or being deleted. |
| `Require Keep Equipped Modifier` | `true` | Yes | When on, the quickbar is only kept on worlds where the vanilla death penalty keeps equipped items. When off, the quickbar is kept on every world, whatever its death penalty. Equipped quickbar items then come back unequipped, still in their slot. |
| `Keep Extended Quick Slots` | `true` | Yes | When on, items in AzuExtendedPlayerInventory's quick slots are kept along with the quickbar, under the same rules. Has no effect without that mod. |

## How it decides

When you die, the mod checks the world keys the game itself uses for the death penalty:

| World setting | Vanilla | With KeepQuickbar (defaults) |
| --- | --- | --- |
| Keep inventory (`DeathKeepInventory`, Casual) | Everything kept | Unchanged |
| Keep equipped (`DeathKeepEquip`, Very Easy) | Equipped items kept, the rest to the tombstone | Equipped items and the whole quickbar kept, the rest to the tombstone |
| Keep equipped plus `DeathDeleteUnequipped` or `DeathDeleteItems` (custom keys) | Equipped items kept, the rest deleted | Equipped items and the whole quickbar kept, the rest deleted |
| Normal, Easy, Hard, Hardcore (no keep-equipped key) | Vanilla | Unchanged, unless `Require Keep Equipped Modifier` is off |

Skill loss (`DeathSkillsReset` and the skill reduction rate) is not touched.

## Server setup

The mod works without the server, but a dedicated server that also runs it can set and enforce the rules for everyone. Config sync uses [ServerSync](https://github.com/blaxxun-boop/ServerSync), which is built into `KeepQuickbar.dll`; there is nothing extra to install.

1. Install KeepQuickbar on the server the same way as on a client (`BepInEx/plugins`). On a dedicated server it only hosts the settings; it doesn't change any gameplay there.
2. Start the server once to create `BepInEx/config/TimeHorizon.KeepQuickbar.cfg`, then stop it and edit the values. For example, `Keep Quickbar On Death = false` to switch the mod off for everyone.
3. Leave `Lock Configuration = true` (the default) to enforce the values. Start the server.

What players see:

- **Server with the mod, locked:** when a player with the mod joins, the server's values replace theirs for `Keep Quickbar On Death`, `Require Keep Equipped Modifier` and `Keep Extended Quick Slots`. Players can't change them in game; server admins (listed in `adminlist.txt`) still can, and their changes go to everyone. Each player's own config file is left untouched and applies again after they leave.
- **Server with the mod, unlocked:** players still receive the server's values on join, but anyone can change the synced settings in game, and the change is sent to the server and every connected player.
- **Server without the mod (vanilla):** nothing is synced. Each player's own config applies.
- **Player without the mod:** can still join a server that runs it and dies with the vanilla penalty. The mod is not required.
- **Version check:** when both sides run the mod, each must meet the other's minimum compatible version. If they are not compatible, the player is disconnected with a message naming the version needed.
- **Hosting from the game (no dedicated server):** the host's own settings are sent to the other players, and the host plays with the mod as usual.

## Compatibility

- **Game version.** Built and checked for Valheim 1.0.31.
- **Client and server.** Install it on your own game. Installing it on the server is optional and only adds config sync and locking (see [Server setup](#server-setup)).
- **Works on vanilla servers.** Your own client creates your tombstone, so the server does not need the mod. The world's death penalty keys are sent to every client by the game, so the mod sees the server's setting.
- **The server can't require it.** A server running the mod controls the settings for players who have it, but it doesn't kick players who don't.

### Mods checked

| Mod | Version | Verdict | Notes |
| --- | --- | --- | --- |
| Backpacks (Smoothbrain) | 1.3.10 | Compatible | A backpack in your quickbar is kept with everything inside it, because the contents are stored on the backpack item itself. An equipped backpack is kept by the game as usual. The item is never copied, so nothing is duplicated. |
| AzuExtendedPlayerInventory (Azumatt) | 2.6.6 | Compatible | Extra rows go to the tombstone as usual and equipment slots follow the vanilla keep-equipped rule. Its quick slots are kept too while `Keep Extended Quick Slots` is on. |
| ExtraSlots (shudnal) | 1.2.24 | Compatible | Its extra slots sit in rows below the regular inventory, so the quickbar is unaffected. Its equipment slots follow the vanilla keep-equipped rule. To keep its quick, ammo, food or misc slots, use ExtraSlots' own `Extra slots - Death tweaks` options; `Keep Extended Quick Slots` does not apply to ExtraSlots. |
| Creature Level and Loot Control (Smoothbrain) | 5.0.7 | Compatible | Items its config marks as never lost on death stay kept. KeepQuickbar runs after CLLC's death handling, so the two don't conflict. |
| HUDCompass (Neobotics) | 1.2.1 | Compatible | KeepQuickbar runs before it, so its "remove the death pin when no tombstone was created" option still sees the right item count. |

## Known limitations

- **Quickbar means the top inventory row.** That is the row vanilla's hotkey bar shows (keys 1-8). If a mod makes the inventory wider, the whole top row is kept, since the hotkey bar shows the whole row.
- **Hotbar row switching.** ExtraSlots' optional "Switch inventory rows" feature can point the hotkey bar at another row. KeepQuickbar still keeps the top row only.

## More mods by TimeHorizon

<!-- pack:more-mods -->
- **Varða Skyroads** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/VardaSkyroads), [GitHub](https://github.com/TimeHorizonDev/VardaSkyroads)): a fixed network of guarded, rune-carved cairns; defeat a stone's guard, rise up its beam, and fly to the stones you know.
- **ForsakenAnywhere** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/ForsakenAnywhere), [GitHub](https://github.com/TimeHorizonDev/ForsakenAnywhere)): build an Eikthyr offering altar and Forsaken trophy stones anywhere, for random-spawn playthroughs.
- **NonCombatStamina** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/NonCombatStamina), [GitHub](https://github.com/TimeHorizonDev/NonCombatStamina)): unlimited stamina while out of combat for running, jumping, sneaking, riding and using tools, with per-action toggles.
<!-- /pack:more-mods -->

## Building from source

This project targets .NET Framework 4.8 and needs a Valheim install with BepInEx plus publicized `assembly_valheim` and `assembly_utils` assemblies.

1. Copy `Environment.props.example` to `Environment.props` and set `ValheimDir` (and the other paths if yours differ). `Environment.props` is git-ignored.
2. Build the Release configuration with Visual Studio or MSBuild (`msbuild KeepQuickbar.csproj /restore /p:Configuration=Release`).
3. The output is `bin\Release\KeepQuickbar.dll`, with ServerSync already merged in. The build runs the .NET, code-style and SonarAnalyzer.CSharp analyzers; a release build should have no warnings.
4. To build store zips, run `.\pack.ps1` (Hexium and Thunderstore) or `.\pack.ps1 -Store Hexium` / `.\pack.ps1 -Store Thunderstore`. Each zip is written to `..\_Publish\TimeHorizon-KeepQuickbar-<version>-<Store>.zip`. The store README is generated at pack time with that store's links only.

If `..\Build\VerifyVanillaAccess.targets` exists next to the project folder (the author's setup), each build also checks that the DLL never touches a non-public game member directly. Builds without that folder skip the check.

If `Environment.props` is missing, the project falls back to `..\..\ValheimDev` relative to the project directory, with the usual `valheim_Data\Managed`, `publicized_assemblies`, `BepInEx\core` and `unstripped_corlib` layout.

## Bugs and suggestions

Share bug reports on [Issues](https://github.com/TimeHorizonDev/ValheimMods/issues) and ideas on [Discussions](https://github.com/TimeHorizonDev/ValheimMods/discussions).

## License

KeepQuickbar is released under the MIT License. See [LICENSE](LICENSE).

This package includes [ServerSync](https://github.com/blaxxun-boop/ServerSync) by blaxxun-boop, licensed under MIT No Attribution (MIT-0). The license text is in `libs/ServerSync.LICENSE.txt`. ServerSync is merged into `KeepQuickbar.dll` at build time.

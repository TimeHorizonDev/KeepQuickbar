# KeepQuickbar

When you die, whatever is on your quickbar stays with you. The rest of your inventory drops into your tombstone the way it always has, so death still costs you something. You just don't lose the tools you need to go get it back.

Valheim's casual difficulty setting lets you keep your equipped items on death, but only what you're wearing or holding at that moment. Die while carrying a pickaxe, or with your hands empty, and you respawn without a weapon. Most survival games solve this a better way. You keep a small, deliberate set of gear (your hotbar) and drop the rest of your pack. That's easy to understand, plus you control what's on the line, because you choose what goes on your quickbar.

The result is that you get back up and keep playing the same game you were playing before. A death still costs you a trip back for loot, but avoids the gearless corpse run that breaks the flow.

## Features

- **Keeps the quickbar on death.** Items in the top inventory row stay in their slots.
- **Follows the world's death penalty.** By default the quickbar is kept on worlds that already keep equipped items (the vanilla `DeathKeepEquip` world key, set by the Casual and Very Easy death penalty).
- **Equipped items work as in vanilla.** Equipped items anywhere in your inventory are kept by the game as usual; this mod also keeps unequipped quickbar items.
- **Item-deleting penalties.** If the world deletes items on death as well as keeping equipped items, quickbar items stay with you.
- **A clear camp when nothing is left to drop.** If everything you carried was equipped or in your quickbar, no tombstone is left behind.
- **The quickbar is the top inventory row**, the one the hotkey bar shows (keys 1-8). If a mod makes the inventory wider, the whole top row is kept. ExtraSlots' optional "Switch inventory rows" can point the hotkey bar at another row; KeepQuickbar still keeps the top row.

## Installation

- **Mod manager (recommended):** install with Gale or r2modman. BepInExPack Valheim and Jötunn are required.
- **Manual:** install BepInExPack Valheim and Jötunn, then copy `KeepQuickbar.dll` into `BepInEx/plugins`.
- **Server (optional):** install Jötunn and KeepQuickbar on the dedicated server too if you want the server to set the settings. See [Server setup](#server-setup).

## Configuration

The config file is `BepInEx/config/TimeHorizon.KeepQuickbar.cfg`, created on first launch. Settings are in the `[General]` section and can be changed in game with a configuration manager; changes apply immediately. On a server that runs this mod, the synced settings come from the server and only a server admin can change them. Your own file is used again after you leave.

| Setting | Default | Synced | Description |
| --- | --- | --- | --- |
| `Keep Quickbar On Death` | `true` | Yes | When on, items in your quickbar stay in their slots when you die. |
| `Require Keep Equipped Modifier` | `true` | Yes | When on, the quickbar is kept on worlds where the vanilla death penalty keeps equipped items. When off, the quickbar is kept on every world, whatever its death penalty. Equipped quickbar items then come back unequipped, still in their slot. |
| `Keep Extended Quick Slots` | `true` | Yes | When on, items in AzuExtendedPlayerInventory's quick slots are kept along with the quickbar, under the same rules. This setting applies only when that mod is installed. |

## How it works with the death penalty

When you die, the mod checks the world keys the game itself uses for the death penalty:

| World setting | Vanilla | With KeepQuickbar (defaults) |
| --- | --- | --- |
| Keep inventory (`DeathKeepInventory`, Casual) | Everything kept | Unchanged |
| Keep equipped (`DeathKeepEquip`, Very Easy) | Equipped items kept, the rest to the tombstone | Equipped items and the whole quickbar kept, the rest to the tombstone |
| Keep equipped plus `DeathDeleteUnequipped` or `DeathDeleteItems` (custom keys) | Equipped items kept, the rest deleted | Equipped items and the whole quickbar kept, the rest deleted |
| Normal, Easy, Hard, Hardcore (the keep-equipped key is off) | Vanilla | Unchanged, unless `Require Keep Equipped Modifier` is off |

Skill loss (`DeathSkillsReset` and the skill reduction rate) stays as the world sets it.

## Server setup

The mod works on your client alone. Install it on a dedicated server as well if you want the server to set the rules for everyone. Jötunn is required: install Jötunn on clients and on the server. When both sides have Jötunn, they need the same Jötunn version.

1. Install Jötunn and KeepQuickbar on the server the same way as on a client (`BepInEx/plugins`). On a dedicated server it hosts the settings.
2. Start the server once to create `BepInEx/config/TimeHorizon.KeepQuickbar.cfg`, then stop it and edit the values. For example, `Keep Quickbar On Death = false` to switch the mod off for everyone.
3. Start the server.

What players see:

- **Server with the mod:** when a player with the mod joins, the server's values are used for `Keep Quickbar On Death`, `Require Keep Equipped Modifier` and `Keep Extended Quick Slots`. Regular players cannot change those settings. A server admin (listed in `adminlist.txt`) can change them, and the change applies to everyone. Each player's own config file stays as it is and applies again after they leave.
- **Server running vanilla:** each player's own config applies.
- **Player on a vanilla client:** can join a server that runs the mod and dies with the vanilla penalty.
- **Version check:** when both sides run the mod, the major and minor version must match. A different patch is allowed. A mismatch disconnects the player and names the version that is needed.
- **Hosting from the game (no dedicated server):** the host's own settings are sent to the other players, and the host plays with the mod as usual. The host needs Jötunn as well.

## Compatibility

- **Game version.** Built for Valheim 1.0.32.
- **Client and server.** Install it on your own game. Installing it on the server is optional and lets the server set the synced settings (see [Server setup](#server-setup)). Jötunn is required either way.
- **Works on vanilla servers.** Your own client creates your tombstone, so the server can run without the mod. The world's death penalty keys are sent to every client by the game, so the mod sees the server's setting.
- **Optional for players.** A server running the mod controls the settings for players who have it. Other players can join and use the vanilla death penalty.

### Mods checked

| Mod | Version | Verdict | Notes |
| --- | --- | --- | --- |
| Backpacks (Smoothbrain) | 1.3.10 | Compatible | A backpack in your quickbar is kept with everything inside it, because the contents are stored on the backpack item itself. An equipped backpack is kept by the game as usual. The item stays unique; contents stay inside it. |
| AzuExtendedPlayerInventory (Azumatt) | 2.6.6 | Compatible | Extra rows go to the tombstone as usual and equipment slots follow the vanilla keep-equipped rule. Its quick slots are kept too while `Keep Extended Quick Slots` is on. |
| ExtraSlots (shudnal) | 1.2.24 | Compatible | Its extra slots sit in rows below the regular inventory, so the quickbar is unaffected. Its equipment slots follow the vanilla keep-equipped rule. To keep its quick, ammo, food or misc slots, use ExtraSlots' own `Extra slots - Death tweaks` options; `Keep Extended Quick Slots` applies to AzuExtendedPlayerInventory only. |
| Creature Level and Loot Control (Smoothbrain) | 5.0.7 | Compatible | Items its config marks as kept on death stay kept. KeepQuickbar runs after CLLC's death handling, so the two work together. |
| HUDCompass (Neobotics) | 1.2.1 | Compatible | KeepQuickbar runs before it, so its "remove the death pin when no tombstone was created" option still sees the right item count. |

## Building from source

This project targets .NET Framework 4.8 and needs a Valheim install with BepInEx plus publicized `assembly_valheim` and `assembly_utils` assemblies.

1. Copy `Environment.props.example` to `Environment.props` and set `ValheimDir` (and the other paths if yours differ). `Environment.props` is git-ignored.
2. Build the Release configuration with Visual Studio or MSBuild (`msbuild KeepQuickbar.csproj /restore /p:Configuration=Release`).
3. The output is `bin\Release\KeepQuickbar.dll`. Jötunn is referenced and is not copied into the DLL; players install Jötunn separately. The build runs the .NET, code-style and SonarAnalyzer.CSharp analyzers; a release build should have no warnings.
4. To build store zips, run the shared pack script from the author's tools folder next to the project (`..\Build`): `..\Build\Publish\Pack-Mod.ps1 -Mod KeepQuickbar` (Hexium and Thunderstore), or add `-Store Hexium` / `-Store Thunderstore`. This mod's packing settings are in `pack.json`. Each zip is written to `..\_Publish\TimeHorizon-KeepQuickbar-<version>-<Store>.zip`. The store README is generated at pack time with that store's links only.

If `..\Build\VerifyVanillaAccess.targets` exists next to the project folder (the author's setup), each build also checks that the DLL never touches a non-public game member directly. Builds without that folder skip the check.

If `Environment.props` is missing, the project falls back to `..\..\ValheimDev` relative to the project directory, with the usual `valheim_Data\Managed`, `publicized_assemblies`, `BepInEx\core`, `unstripped_corlib` and `BepInEx\plugins\ValheimModding-Jotunn` layout.

## Bugs and suggestions

Share bug reports on [Issues](https://github.com/TimeHorizonDev/ValheimMods/issues) and ideas on [Discussions](https://github.com/TimeHorizonDev/ValheimMods/discussions).

## License

KeepQuickbar is released under the MIT License. See [LICENSE](https://github.com/TimeHorizonDev/KeepQuickbar/blob/main/LICENSE).

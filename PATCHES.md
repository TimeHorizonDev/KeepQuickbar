# Harmony patches

KeepQuickbar uses prefix and finalizer hooks. There are no transpilers.

Jötunn sends the admin-only settings and, when both sides have the mod, checks that the major and minor versions match. It has no hook for death or tombstone handling, so those stay plain Harmony patches.

## What Jötunn does

| Piece of work | How |
| --- | --- |
| Synced settings | `ConfigurationManagerAttributes.IsAdminOnly` on `Keep Quickbar On Death`, `Require Keep Equipped Modifier`, and `Keep Extended Quick Slots`. `SynchronizationManager` sends the server's values. |
| Who can change them | A server admin. The server drops a change from anyone else. |
| Vanilla server | `[SynchronizationMode(AdminOnlyStrictness.IfOnServer)]`. When the server does not run this mod, those entries stay local, so each player's own config still applies. |
| Version check | `[NetworkCompatibility(CompatibilityLevel.VersionCheckOnly, VersionStrictness.Minor)]`. Checked only when both sides have the mod. A different patch is allowed. A vanilla client can join, and a client with the mod can join a vanilla server. |
| Dedicated server | Config is bound so the server can send it. Gameplay patches are not applied. The server loads no assets. |

| Target | Hook | Why |
| --- | --- | --- |
| `Player.OnDeath` | Prefix | Mark that the local player is dying, so the tombstone patch only acts on a real death, not the item-set console command. |
| `Player.OnDeath` | Finalizer | Always clear that flag, even if OnDeath or another mod's patch throws. |
| `Player.CreateTombStone` | Prefix (`Priority.High`) | Take quickbar items, and optional extended quick-slot items, out of the inventory so vanilla neither deletes them nor moves them into the tombstone. Runs after Creature Level and Loot Control's item-loss prefix and before default-priority prefixes such as HUDCompass. |
| `Player.CreateTombStone` | Finalizer | Put the held items back after every mod's postfix, even if tombstone creation throws. |

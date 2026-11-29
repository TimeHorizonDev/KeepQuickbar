# Harmony patches

KeepQuickbar uses prefix and finalizer hooks. There are no transpilers. ServerSync, merged into the DLL, adds its own hooks for config sync and version checks.

| Target | Hook | Why |
| --- | --- | --- |
| `Player.OnDeath` | Prefix | Mark that the local player is dying, so the tombstone patch only acts on a real death, not the item-set console command. |
| `Player.OnDeath` | Finalizer | Always clear that flag, even if OnDeath or another mod's patch throws. |
| `Player.CreateTombStone` | Prefix (`Priority.High`) | Take quickbar items, and optional extended quick-slot items, out of the inventory so vanilla neither deletes them nor moves them into the tombstone. Runs after Creature Level and Loot Control's item-loss prefix and before default-priority prefixes such as HUDCompass. |
| `Player.CreateTombStone` | Finalizer | Put the held items back after every mod's postfix, even if tombstone creation throws. |

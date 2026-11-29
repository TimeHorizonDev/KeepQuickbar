using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using ServerSync;
using UnityEngine;

internal static class PluginDetails
{
	public const string AUTHOR = "TimeHorizon";
	public const string NAME = "KeepQuickbar";
	public const string GUID = AUTHOR + "." + NAME;
	public const string VERSION = "1.0.1";
	// Oldest version that can join a server running this version (and vice versa). Raise this only when
	// a release changes what the synced settings mean.
	public const string MINIMUM_REQUIRED_VERSION = "1.0.0";
	public const string DESC = "Keep your whole quickbar on death when the world keeps equipped items.";
}

[BepInPlugin(PluginDetails.GUID, PluginDetails.NAME, PluginDetails.VERSION)]
public class KeepQuickbar : BaseUnityPlugin
{
	public static readonly ManualLogSource ModLogger = BepInEx.Logging.Logger.CreateLogSource(PluginDetails.NAME);
	public static bool IsDedicatedServer => SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;

	// ServerSync (merged into this DLL by ILRepack). The name is the sync channel and must never change.
	// ModRequired is false, so vanilla clients can still join a server that runs this mod, and a client
	// with this mod can still join a vanilla server (its own config applies there).
	internal static readonly ConfigSync ConfigSync = new ConfigSync(PluginDetails.GUID)
	{
		DisplayName = PluginDetails.NAME,
		CurrentVersion = PluginDetails.VERSION,
		MinimumRequiredVersion = PluginDetails.MINIMUM_REQUIRED_VERSION,
		ModRequired = false
	};

	// The quickbar is inventory row 0 (the slots bound to keys 1-8). Inventory.GetBoundItems uses the same test.
	internal const int QuickbarRow = 0;

	private static ConfigEntry<bool> _isEnabled;
	private static ConfigEntry<bool> _requireKeepEquipModifier;
	private static ConfigEntry<bool> _keepExtendedQuickSlots;

	// AzuExtendedPlayerInventory adds its own hotkeyed quick slots in extra rows at the bottom of the
	// player inventory. Optional: resolved once, on the first death, through its public API.
	internal const string AzuEPIGuid = "Azumatt.AzuExtendedPlayerInventory";
	private static bool s_azuEPIResolved;
	private static Func<List<ItemDrop.ItemData>> s_azuEPIQuickSlotItems;
	// Returned when there are no extended quick slots. Read-only by convention; never modified.
	private static readonly List<ItemDrop.ItemData> s_noItems = new List<ItemDrop.ItemData>();

	// True only while Player.OnDeath runs for the local player. CreateTombStone is also called by the
	// item set console command, which must keep vanilla behavior.
	private static bool _inDeath;
	// Quickbar items held out of the inventory while vanilla builds the tombstone.
	private static readonly List<ItemDrop.ItemData> _keptItems = new List<ItemDrop.ItemData>();
	private static Inventory _keptFrom;

	[HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
	public static class OnDeathPatch
	{
		/// <summary>
		/// Mark that the local player is dying, so the CreateTombStone patch only acts on a real death.
		/// </summary>
		[HarmonyPrefix]
		public static void Prefix(Player __instance)
		{
			_inDeath = __instance == Player.m_localPlayer && __instance.IsOwner();
		}

		/// <summary>
		/// Always clear the flag, even if OnDeath (or another mod's patch on it) throws.
		/// </summary>
		[HarmonyFinalizer]
		public static Exception Finalizer(Exception __exception)
		{
			_inDeath = false;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.CreateTombStone))]
	public static class CreateTombStonePatch
	{
		/// <summary>
		/// Before vanilla builds the tombstone, take the quickbar items out of the player's inventory so
		/// vanilla neither deletes them (DeathDeleteItems / DeathDeleteUnequipped) nor moves them into the
		/// tombstone. Vanilla then handles everything else exactly as usual. If nothing else is left to
		/// drop, vanilla's own NrOfItems() check skips the tombstone, so no empty tombstone is created.
		/// </summary>
		// Priority.High (600) runs after CreatureLevelAndLootControl's item-loss prefix (700), which swaps the
		// inventory list for one that only holds the items it lets you lose, and before prefixes at the
		// default priority (400) such as HUDCompass, which counts the inventory to tell whether a tombstone
		// will be created. Everything this prefix removes is put back by the finalizer below, which runs
		// after every mod's postfix.
		[HarmonyPrefix]
		[HarmonyPriority(Priority.High)]
		public static void Prefix(Player __instance)
		{
			_keptItems.Clear();
			_keptFrom = null;

			if (!_inDeath || !ShouldKeepQuickbar())
			{
				return;
			}

			Inventory inventory = __instance.GetInventory();
			if (inventory == null)
			{
				return;
			}

			// With keep-equipped on, vanilla already keeps equipped items in place, so leave them to vanilla.
			// Without it (only possible with Require Keep Equipped Modifier off), vanilla unequips everything
			// first, so equipped quickbar items are held out too. They come back unequipped, in their slot.
			bool vanillaKeepsEquipped = ZoneSystem.instance.GetGlobalKey(GlobalKeys.DeathKeepEquip);

			// GetAllItems is public and returns the inventory's own list, so no private access is needed.
			List<ItemDrop.ItemData> items = inventory.GetAllItems();

			// The quickbar is the whole top row, the same items vanilla's hotkey bar shows (GetBoundItems).
			foreach (ItemDrop.ItemData item in items)
			{
				if (item != null && item.m_gridPos.y == QuickbarRow)
				{
					TryKeep(item, vanillaKeepsEquipped);
				}
			}

			if (_keepExtendedQuickSlots.Value)
			{
				List<ItemDrop.ItemData> quickSlotItems = GetExtendedQuickSlotItems();
				if (quickSlotItems != null)
				{
					// Only items that are really in this inventory list right now.
					foreach (ItemDrop.ItemData item in quickSlotItems.Where(i => i != null && items.Contains(i)))
					{
						TryKeep(item, vanillaKeepsEquipped);
					}
				}
			}

			if (_keptItems.Count == 0)
			{
				return;
			}

			items.RemoveAll(item => _keptItems.Contains(item));
			_keptFrom = inventory;
		}

		/// <summary>
		/// Put the held quickbar items back into the same slots. Runs as a finalizer so the items are
		/// restored even if vanilla or another mod throws while creating the tombstone.
		/// </summary>
		[HarmonyFinalizer]
		public static Exception Finalizer(Exception __exception)
		{
			if (_keptFrom != null && _keptItems.Count > 0)
			{
				RestoreItems(_keptFrom, _keptItems);
				ModLogger.LogInfo($"Kept {_keptItems.Count} quickbar item(s) on death.");
			}

			_keptItems.Clear();
			_keptFrom = null;
			return __exception;
		}

		private static void TryKeep(ItemDrop.ItemData item, bool vanillaKeepsEquipped)
		{
			// Vanilla never drops quest items, so they stay in the inventory as they are.
			if (item.m_shared.m_questItem)
			{
				return;
			}
			if (item.m_equipped && vanillaKeepsEquipped)
			{
				return;
			}
			if (!_keptItems.Contains(item))
			{
				_keptItems.Add(item);
			}
		}

		/// <summary>
		/// Items in AzuExtendedPlayerInventory's quick slots, or an empty list when that mod isn't installed or
		/// its API can't be found. The API method is looked up once and cached; this only runs on death.
		/// </summary>
		private static List<ItemDrop.ItemData> GetExtendedQuickSlotItems()
		{
			if (!s_azuEPIResolved)
			{
				s_azuEPIResolved = true;
				if (Chainloader.PluginInfos.TryGetValue(AzuEPIGuid, out PluginInfo info) && info.Instance != null)
				{
					try
					{
						Type api = info.Instance.GetType().Assembly.GetType("AzuExtendedPlayerInventory.API");
						MethodInfo method = api == null ? null : AccessTools.Method(api, "GetQuickSlotsItems", Type.EmptyTypes);
						if (method != null && method.IsStatic && method.ReturnType == typeof(List<ItemDrop.ItemData>))
						{
							s_azuEPIQuickSlotItems = AccessTools.MethodDelegate<Func<List<ItemDrop.ItemData>>>(method);
						}
					}
					catch (Exception e)
					{
						ModLogger.LogWarning($"Compatibility: {e.Message}");
					}
					if (s_azuEPIQuickSlotItems == null)
					{
						ModLogger.LogWarning("Compatibility: Could not find AzuExtendedPlayerInventory.API.GetQuickSlotsItems. Its quick slots are not kept.");
					}
				}
			}

			if (s_azuEPIQuickSlotItems == null)
			{
				return s_noItems;
			}

			try
			{
				return s_azuEPIQuickSlotItems();
			}
			catch (Exception e)
			{
				ModLogger.LogWarning($"Compatibility: AzuExtendedPlayerInventory quick slots could not be read: {e.Message}");
				return s_noItems;
			}
		}

		/// <summary>
		/// Re-add items at their original grid positions. Vanilla only leaves equipped and quest items behind,
		/// and those were never held out, so the original slots are free. If a slot is somehow taken (another
		/// mod changed the inventory), the item goes to the first free slot instead, and is dropped at the
		/// player's feet only as a last resort so it is never lost.
		/// </summary>
		private static void RestoreItems(Inventory inventory, List<ItemDrop.ItemData> items)
		{
			// Adding to the inventory's own list places the item at its m_gridPos without the stack merging
			// that Inventory.AddItem does.
			List<ItemDrop.ItemData> inventoryItems = inventory.GetAllItems();
			int width = inventory.GetWidth();
			int height = inventory.GetHeight();
			bool changed = false;
			foreach (ItemDrop.ItemData item in items)
			{
				Vector2i pos = item.m_gridPos;
				// Inventory-size mods can change the grid; never put an item outside it, where it would be invisible.
				bool inBounds = pos.x >= 0 && pos.y >= 0 && pos.x < width && pos.y < height;
				if (inBounds && inventory.GetItemAt(pos.x, pos.y) == null)
				{
					inventoryItems.Add(item);
					changed = true;
					continue;
				}

				Vector2i free = s_findEmptySlot != null ? s_findEmptySlot(inventory, false) : new Vector2i(-1, -1);
				if (free.x >= 0)
				{
					item.m_gridPos = free;
					inventoryItems.Add(item);
					changed = true;
					ModLogger.LogWarning($"Slot ({pos.x}, {pos.y}) was taken or outside the inventory; moved {item.m_shared.m_name} to slot ({free.x}, {free.y}).");
					continue;
				}

				ModLogger.LogWarning($"No room to keep {item.m_shared.m_name}; dropping it at the player's position.");
				Player player = Player.m_localPlayer;
				if (player != null)
				{
					ItemDrop.DropItem(item, item.m_stack, player.transform.position + Vector3.up, Quaternion.identity);
				}
			}

			if (changed)
			{
				s_inventoryChanged?.Invoke(inventory, false, false);
			}
		}
	}

	/// <summary>
	/// True when the quickbar should be kept on this death: the mod is on, the world does not already keep
	/// the whole inventory, and (unless that check is turned off) the world keeps equipped items.
	/// </summary>
	internal static bool ShouldKeepQuickbar()
	{
		if (!_isEnabled.Value || ZoneSystem.instance == null)
		{
			return false;
		}
		// Vanilla keeps everything with DeathKeepInventory; nothing to do.
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.DeathKeepInventory))
		{
			return false;
		}
		if (_requireKeepEquipModifier.Value && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.DeathKeepEquip))
		{
			return false;
		}
		return true;
	}

	// Inventory.Changed and Inventory.FindEmptySlot are private in the game assembly. The publicized
	// reference only makes them visible to the compiler; the runtime still enforces access, so they are
	// called through delegates built once when the class loads. Both are only used on death.
	private static readonly Action<Inventory, bool, bool> s_inventoryChanged = CreateInventoryDelegate<Action<Inventory, bool, bool>>("Changed", typeof(bool), typeof(bool));
	private static readonly Func<Inventory, bool, Vector2i> s_findEmptySlot = CreateInventoryDelegate<Func<Inventory, bool, Vector2i>>("FindEmptySlot", typeof(bool));

	private static T CreateInventoryDelegate<T>(string name, params Type[] parameters) where T : Delegate
	{
		try
		{
			MethodInfo method = AccessTools.Method(typeof(Inventory), name, parameters);
			if (method != null)
			{
				return AccessTools.MethodDelegate<T>(method);
			}
		}
		catch (Exception e)
		{
			ModLogger.LogWarning($"Compatibility: {e.Message}");
		}
		ModLogger.LogWarning($"Compatibility: Could not find Inventory.{name}. Kept items are still restored, but the inventory may not refresh until it changes again.");
		return null;
	}

	private readonly Harmony _harmony = new Harmony(PluginDetails.GUID);

	[SuppressMessage("Major Code Smell", "S2696:Writing to a static field from an instance method",
		Justification = "BepInEx calls the instance Awake once per plugin; it must publish the config entries to the static Harmony patch code.")]
	public void Awake()
	{
		// Config and ServerSync are set up on clients and dedicated servers alike, so a server running the
		// mod can send (and, when locked, enforce) its values. Gameplay patches are client-only: the dying
		// player's own client creates the tombstone and owns its inventory.
		ConfigEntry<bool> lockConfiguration = Config.Bind("General", "Lock Configuration", true, "Set on the server. When on, the server's values for the synced settings are enforced on every player and only server admins can change them. When off, players can change the synced settings in game and the change applies to everyone on the server. Has no effect on servers without this mod.");
		ConfigSync.AddLockingConfigEntry(lockConfiguration);

		_isEnabled = Config.Bind("General", "Keep Quickbar On Death", true, "When on, items in your quickbar (the top inventory row, keys 1-8) stay in their slots when you die instead of going to your tombstone or being deleted. Synced with the server.");
		ConfigSync.AddConfigEntry(_isEnabled);

		_requireKeepEquipModifier = Config.Bind("General", "Require Keep Equipped Modifier", true, "When on (the default), the quickbar is only kept on worlds where the vanilla death penalty keeps equipped items (the DeathKeepEquip world key, set by the Very Easy death penalty or the keep equipped modifier). When off, the quickbar is kept on every world, whatever its death penalty. Synced with the server.");
		ConfigSync.AddConfigEntry(_requireKeepEquipModifier);

		_keepExtendedQuickSlots = Config.Bind("General", "Keep Extended Quick Slots", true, "When on, items in AzuExtendedPlayerInventory's quick slots (its extra hotkeyed slots) are kept along with the quickbar, under the same rules. Has no effect without that mod. Synced with the server.");
		ConfigSync.AddConfigEntry(_keepExtendedQuickSlots);

		if (IsDedicatedServer)
		{
			ModLogger.LogInfo("Dedicated server: hosting config sync only, gameplay patches not applied.");
			return;
		}

		_harmony.PatchAll(Assembly.GetExecutingAssembly());
	}
}

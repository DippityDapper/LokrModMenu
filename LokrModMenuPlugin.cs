using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using LokrModAPI;
using LokrModAPI.Diagnostics;
using LokrModAPI.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LokrModMenu
{
	/// <summary>Global mod menu popup and hotkey entry point. Other plugins extend via <see cref="ModMenuAPI"/>.</summary>
	[BepInPlugin(Guid, Name, Version)]
	[BepInDependency(LokrModAPIPlugin.Guid)]
	public class LokrModMenuPlugin : BaseUnityPlugin
	{
		/// <summary>This plugin's BepInEx GUID.</summary>
		public const string Guid = "com.lokrmodding.modmenu";
		/// <summary>This plugin's display name.</summary>
		public const string Name = "LoKR Mod Menu";
		/// <summary>This plugin's version string.</summary>
		public const string Version = "1.1.4";

		internal static ManualLogSource Log;
		internal static ConfigEntry<KeyCode> ToggleMenuKey;
		internal static ConfigEntry<bool> ToggleMenuControl;
		internal static ConfigEntry<bool> ToggleMenuShift;
		internal static ConfigEntry<bool> ToggleMenuAlt;
		/// <summary>When true, bare F2 also toggles the mod menu (F3 is left for SRDebugger).</summary>
		internal static ConfigEntry<bool> AlsoToggleOnF2;

		private Harmony harmony;

		private void Awake()
		{
			Log = Logger;

			// Legacy config key names kept so existing .cfg files keep working.
			ToggleMenuKey = Config.Bind(
				"Hotkeys",
				"ToggleCharacterLab",
				KeyCode.BackQuote,
				"Primary key for the mod menu popup. Backquote (`) works on Linux/Proton where bare F-keys are often stolen by the desktop.");

			ToggleMenuControl = Config.Bind(
				"Hotkeys",
				"ToggleCharacterLabControl",
				false,
				"Require Control held with the mod menu hotkey.");

			ToggleMenuShift = Config.Bind(
				"Hotkeys",
				"ToggleCharacterLabShift",
				false,
				"Require Shift held with the mod menu hotkey.");

			ToggleMenuAlt = Config.Bind(
				"Hotkeys",
				"ToggleCharacterLabAlt",
				false,
				"Require Alt held with the mod menu hotkey.");

			AlsoToggleOnF2 = Config.Bind(
				"Hotkeys",
				"AlsoToggleOnF2",
				true,
				"Also listen for bare F2. F3 is reserved for SRDebugger (Ctrl+Shift+F3 opens Options).");

			RegisterHotkeys();
			ModMenuAPI.RegisterButton(
				"dump-scene-hierarchy",
				"Dump scene hierarchy",
				DumpActiveScene,
				sortOrder: 90);

			SceneManager.sceneLoaded += OnSceneLoaded;

			harmony = new Harmony(Guid);
			harmony.PatchAll();

			Log.LogInfo(string.Format(
				"{0} v{1} loaded — press {2} to open the mod menu{3}. Plugins register entries via ModMenuAPI.",
				Name,
				Version,
				DescribePrimaryBinding(),
				AlsoToggleOnF2.Value ? " (F2 also bound)" : string.Empty));
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
		}

		private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			ModMenuOverlay.ForceClose();
		}

		private static void RegisterHotkeys()
		{
			KeyBinding primary = BuildPrimaryBinding();
			KeyBinding bareF2 = new KeyBinding(KeyCode.F2);

			GameInputPoll.Register("ToggleModMenu", primary, ModMenuAPI.Toggle);
			GameInputPoll.Unregister("ToggleModMenuF3");

			KeyBinding backQuote = new KeyBinding(KeyCode.BackQuote);
			if (!primary.Equals(backQuote))
			{
				GameInputPoll.Register("ToggleModMenuBackQuote", backQuote, ModMenuAPI.Toggle);
			}

			if (AlsoToggleOnF2.Value && !primary.Equals(bareF2))
			{
				GameInputPoll.Register("ToggleModMenuF2", bareF2, ModMenuAPI.Toggle);
			}
			else
			{
				GameInputPoll.Unregister("ToggleModMenuF2");
			}
		}

		private static KeyBinding BuildPrimaryBinding()
		{
			return new KeyBinding(
				ToggleMenuKey.Value,
				ToggleMenuControl.Value,
				ToggleMenuShift.Value,
				ToggleMenuAlt.Value);
		}

		private static string DescribePrimaryBinding()
		{
			return BuildPrimaryBinding().ToString();
		}

		/// <summary>Writes the live scene tree via <see cref="SceneHierarchyDumper"/> (F-keys are often stolen on Linux).</summary>
		private static void DumpActiveScene()
		{
			SceneHierarchyDumper.Dump(SceneManager.GetActiveScene(), ModAPI.Config.SceneDumpPath.Value);
		}
	}
}

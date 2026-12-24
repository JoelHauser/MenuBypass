using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace MenuBypass
{
    /// <summary>
    /// SPT only ever offers the PvE Zone: the server sends PvP Zone and PvP Season as "locked".
    /// This skips the "Select profile and mode" screen by answering it with PvE itself, and hides
    /// the main menu's PvE Zone button that would open the screen again.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    // Soft: only makes SPT Leaderboard load first when it is installed, so Load can see it
    [BepInDependency(LeaderboardGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.mybutthasarash.menubypass";
        public const string PluginName = "Menu Bypass";

        /// <summary>Must match the csproj's Version.</summary>
        public const string PluginVersion = "1.0.2";

        /// <summary>SPT Leaderboard: its PvP Season profile is picked on the mode screen.</summary>
        private const string LeaderboardGuid = "harmonyzt.SPTLeaderboard";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> SkipScreen;
        internal static ConfigEntry<bool> HideButton;

        private readonly HotReloadTeardown _teardown = new HotReloadTeardown();

        public override void Load()
        {
            Logger = Log;

            SkipScreen = Config.Bind("General", "Skip the profile and mode screen", true,
                "Go straight to your PvE profile at startup instead of showing the Select Profile and Mode screen. "
                + "A profile with no character yet still gets the screen, so you can create one.");
            HideButton = Config.Bind("General", "Hide the PvE Zone button", true,
                "Hide the PvE Zone button in the main menu, which only reopens the mode screen.");

            // SPT Leaderboard needs the mode screen and the button that reopens it: change nothing
            if (IL2CPPChainloader.Instance.Plugins.ContainsKey(LeaderboardGuid))
            {
                Log.LogInfo($"{PluginName} {PluginVersion}: SPT Leaderboard is installed and uses the mode screen, "
                    + "so Menu Bypass is standing down.");
                return;
            }

            EventHandler onHideChanged = (_, _) => MenuButton.Apply();
            HideButton.SettingChanged += onHideChanged;
            _teardown.Add(() => HideButton.SettingChanged -= onHideChanged);

            Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);
            var runner = AddComponent<MenuBypassRunner>();
            _teardown.Add(() => { if (runner != null) UnityEngine.Object.Destroy(runner); });

            // Every MenuBypassPatch uses this Harmony id, so UnpatchSelf still takes them all off on a reload
            var harmony = new Harmony(PluginGuid);
            _teardown.Add(harmony.UnpatchSelf);
            _teardown.Add(MenuButton.Restore);

            int ok = 0, wanted = 0;

            // 1. The screen itself: answer TarkovApplication.ShowCharacterSelectionScreen with PvE.
            wanted++;
            ok += TryPatch(typeof(TarkovApplication), "ShowCharacterSelectionScreen", 7,
                t => new ModeScreen.ShowPrefixPatch(t).Enable());

            // 2. Fallback: if the screen opens anyway, press PvE's button for the player.
            wanted++;
            ok += TryPatch(typeof(CharacterSelectionScreen), "Show", 1,
                t => new ModeScreen.ScreenShowPostfixPatch(t).Enable());

            // 3. The main menu's PvE Zone button. Its own Show is inlined, so hide it from MenuScreen.
            foreach (var (name, args) in new[] { ("Show", 1), ("Show", 5), ("ChangeScreenInGameStatus", 1), ("ChangeToReconnectionAvailable", 1) })
            {
                wanted++;
                ok += TryPatch(typeof(MenuScreen), name, args, t => new MenuButton.MenuPostfixPatch(t).Enable());
            }

            Log.LogInfo($"{PluginName} {PluginVersion} loaded: {ok}/{wanted} patches applied.");
        }

        public override bool Unload()
        {
            _teardown.Run(Log);
            return true;
        }

        /// <summary>SPT 5: each patch is a ModulePatch (MenuBypassPatch); enable creates and enables it for the target found.</summary>
        private static int TryPatch(Type type, string name, int argCount, Action<MethodInfo> enable)
        {
            try
            {
                MethodInfo target = AccessTools.GetDeclaredMethods(type)
                    .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == argCount);
                if (target == null)
                {
                    Logger.LogWarning($"{type.Name}.{name}({argCount}) not found; that part is off.");
                    return 0;
                }

                enable(target);
                return 1;
            }
            catch (Exception e)
            {
                Logger.LogError($"Could not patch {type.Name}.{name}({argCount}): {e}");
                return 0;
            }
        }
    }

    /// <summary>Keeps the PvE Zone button hidden if the game turns it back on.</summary>
    public class MenuBypassRunner : MonoBehaviour
    {
        public MenuBypassRunner(IntPtr pointer) : base(pointer) { }

        private void LateUpdate()
        {
            MenuButton.Tick();
        }
    }
}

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
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.mybutthasarash.menubypass";
        public const string PluginName = "Menu Bypass";

        /// <summary>Must match the csproj's Version.</summary>
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> SkipScreen;
        internal static ConfigEntry<bool> HideButton;

        private readonly HotReloadTeardown _teardown = new HotReloadTeardown();

        public override void Load()
        {
            Logger = Log;

            SkipScreen = Config.Bind("General", "Skip the profile and mode screen", true,
                "Go straight to your PvE profile at startup instead of showing the Select Profile and Mode screen. "
                + "A new profile still goes to character creation.");
            HideButton = Config.Bind("General", "Hide the PvE Zone button", true,
                "Hide the PvE Zone button in the main menu, which only reopens the mode screen.");

            EventHandler onHideChanged = (_, _) => MenuButton.Apply();
            HideButton.SettingChanged += onHideChanged;
            _teardown.Add(() => HideButton.SettingChanged -= onHideChanged);

            Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);
            var runner = AddComponent<MenuBypassRunner>();
            _teardown.Add(() => { if (runner != null) UnityEngine.Object.Destroy(runner); });

            var harmony = new Harmony(PluginGuid);
            _teardown.Add(harmony.UnpatchSelf);
            _teardown.Add(MenuButton.Restore);

            int ok = 0, wanted = 0;

            // 1. The screen itself: answer TarkovApplication.ShowCharacterSelectionScreen with PvE.
            wanted++;
            ok += TryPatch(harmony, typeof(TarkovApplication), "ShowCharacterSelectionScreen", 7,
                prefix: nameof(ModeScreen.ShowPrefix));

            // 2. Fallback: if the screen opens anyway, press PvE's button for the player.
            wanted++;
            ok += TryPatch(harmony, typeof(CharacterSelectionScreen), "Show", 1,
                postfix: nameof(ModeScreen.ScreenShowPostfix));

            // 3. The main menu's PvE Zone button. Its own Show is inlined, so hide it from MenuScreen.
            foreach (var (name, args) in new[] { ("Show", 1), ("Show", 5), ("ChangeScreenInGameStatus", 1), ("ChangeToReconnectionAvailable", 1) })
            {
                wanted++;
                ok += TryPatch(harmony, typeof(MenuScreen), name, args, postfix: nameof(MenuButton.MenuPostfix), owner: typeof(MenuButton));
            }

            Log.LogInfo($"{PluginName} {PluginVersion} loaded: {ok}/{wanted} patches applied.");
        }

        public override bool Unload()
        {
            _teardown.Run(Log);
            return true;
        }

        private static int TryPatch(Harmony harmony, Type type, string name, int argCount,
            string prefix = null, string postfix = null, Type owner = null)
        {
            owner ??= typeof(ModeScreen);
            try
            {
                MethodInfo target = AccessTools.GetDeclaredMethods(type)
                    .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == argCount);
                if (target == null)
                {
                    Logger.LogWarning($"{type.Name}.{name}({argCount}) not found; that part is off.");
                    return 0;
                }

                harmony.Patch(target,
                    prefix: prefix == null ? null : new HarmonyMethod(owner, prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(owner, postfix));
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

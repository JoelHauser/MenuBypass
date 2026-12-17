using System;
using EFT.UI;

namespace MenuBypass
{
    /// <summary>
    /// The main menu's PvE Zone button (<c>MenuScreen._changeGameModeButton</c>), which reopens the
    /// mode screen. <c>ChangeGameModeButton.Show</c> is inlined into its callers and can't be patched,
    /// so the button is found through MenuScreen and kept inactive.
    /// </summary>
    internal static class MenuButton
    {
        private static ChangeGameModeButton _button;
        private static bool _hidden;

        internal static void MenuPostfix(MenuScreen __instance)
        {
            try
            {
                ChangeGameModeButton button = __instance?._changeGameModeButton;
                if (button == null) return;
                _button = button;
                Apply();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Could not hide the PvE Zone button: " + e);
            }
        }

        /// <summary>Hide or show the button to match the config.</summary>
        internal static void Apply()
        {
            if (_button == null) return;
            if (Plugin.HideButton.Value)
            {
                if (_button.gameObject.activeSelf) _button.gameObject.SetActive(false);
                _hidden = true;
            }
            else
            {
                Restore();
            }
        }

        /// <summary>Called every frame: the game may switch the button back on.</summary>
        internal static void Tick()
        {
            if (!_hidden || _button == null) return;
            if (_button.gameObject.activeSelf) _button.gameObject.SetActive(false);
        }

        /// <summary>Put back a button this mod hid (config off, or unload).</summary>
        internal static void Restore()
        {
            if (_hidden && _button != null) _button.gameObject.SetActive(true);
            _hidden = false;
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        internal sealed class MenuPostfixPatch : MenuBypassTargetPatch
        {
            internal MenuPostfixPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(MenuScreen __instance) => MenuPostfix(__instance);
        }
    }
}

using System;
using EFT;
using EFT.UI;
using Il2CppSystem.Threading.Tasks;
using CharacterSelectionResult = EFT.UI.CharacterSelectionScreen.CharacterSelectionResult;
using ScreenController = EFT.UI.CharacterSelectionScreen.CharacterSelectionScreenController;

namespace MenuBypass
{
    /// <summary>
    /// The "Select profile and mode" screen. The startup flow awaits
    /// <c>TarkovApplication.ShowCharacterSelectionScreen</c>, which shows the screen and returns the
    /// player's pick. The prefix returns that pick at once: PvE with the PvE slot's profile, the
    /// same result clicking SELECT (or CREATE on a new profile) gives.
    /// </summary>
    internal static class ModeScreen
    {
        /// <summary>The PvE slot, if the player could pick it on the screen; null otherwise.</summary>
        private static CharacterSelectionProfileData PveSlot(CharacterSelectionDataResponse data)
        {
            if (data == null || !data.ContainsKey(EGameMode.Pve)) return null;
            CharacterSelectionProfileData pve = data[EGameMode.Pve];
            if (pve == null || pve.IsLocked || pve.IsAvailableForPurchase) return null;
            return pve.IsSelectable || pve.IsEmpty ? pve : null;
        }

        internal static bool ShowPrefix(CharacterSelectionDataResponse data, bool startupFlow,
            ref Task<CharacterSelectionResult> __result)
        {
            try
            {
                if (!Plugin.SkipScreen.Value) return true;

                CharacterSelectionProfileData pve = PveSlot(data);
                if (pve == null)
                {
                    Plugin.Logger.LogWarning("No selectable PvE slot in the server's data; showing the mode screen.");
                    return true;
                }

                var completion = new TaskCompletionSource<CharacterSelectionResult>();
                completion.SetResult(new CharacterSelectionResult(EGameMode.Pve, pve, false));
                __result = completion.Task;

                Plugin.Logger.LogInfo("Skipped the mode screen: PvE"
                    + (pve.IsEmpty ? " (new profile, to character creation)." : $" ({pve.Nickname}, level {pve.Level})."));
                return false;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Could not skip the mode screen, showing it: " + e);
                return true;
            }
        }

        /// <summary>Only runs if the prefix let the screen through: picks PvE for the player.</summary>
        internal static void ScreenShowPostfix(ScreenController controller)
        {
            try
            {
                if (!Plugin.SkipScreen.Value || controller == null || !controller.AwaitingSelection) return;

                CharacterSelectionProfileData pve = PveSlot(controller.Data);
                if (pve == null) return;

                controller.Submit(EGameMode.Pve, pve);
                Plugin.Logger.LogInfo("Mode screen opened; selected PvE for the player.");
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Could not select PvE on the mode screen: " + e);
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        internal sealed class ShowPrefixPatch : MenuBypassTargetPatch
        {
            internal ShowPrefixPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static bool Prefix(CharacterSelectionDataResponse data, bool startupFlow, ref Task<CharacterSelectionResult> __result) => ShowPrefix(data, startupFlow, ref __result);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        internal sealed class ScreenShowPostfixPatch : MenuBypassTargetPatch
        {
            internal ScreenShowPostfixPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(ScreenController controller) => ScreenShowPostfix(controller);
        }
    }
}

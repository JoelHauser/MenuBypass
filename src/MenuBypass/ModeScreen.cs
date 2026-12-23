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
    /// same result clicking SELECT gives. A profile with no character yet is left to the game's own
    /// screen: answering for it crashed the game at startup (reported on 1.0.0).
    /// </summary>
    internal static class ModeScreen
    {
        /// <summary>The PvE slot, if it holds a character the player could pick on the screen; null otherwise.</summary>
        private static CharacterSelectionProfileData PveSlot(CharacterSelectionDataResponse data)
        {
            if (data == null || !data.ContainsKey(EGameMode.Pve)) return null;
            CharacterSelectionProfileData pve = data[EGameMode.Pve];
            if (pve == null || pve.IsLocked || pve.IsAvailableForPurchase) return null;
            return pve.IsSelectable && !pve.IsEmpty ? pve : null;
        }

        /// <summary>The server sends the PvE slot as "empty" until the profile's character is created.</summary>
        private static bool NeedsCharacter(CharacterSelectionDataResponse data)
        {
            return data != null && data.ContainsKey(EGameMode.Pve) && data[EGameMode.Pve]?.IsEmpty == true;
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
                    if (NeedsCharacter(data))
                        Plugin.Logger.LogInfo("This profile has no character yet; showing the mode screen so one can be created.");
                    else
                        Plugin.Logger.LogWarning("No selectable PvE slot in the server's data; showing the mode screen.");
                    return true;
                }

                var completion = new TaskCompletionSource<CharacterSelectionResult>();
                completion.SetResult(new CharacterSelectionResult(EGameMode.Pve, pve, false));
                __result = completion.Task;

                Plugin.Logger.LogInfo("Skipped the mode screen: PvE"
                    + $" ({pve.Nickname}, level {pve.Level}).");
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

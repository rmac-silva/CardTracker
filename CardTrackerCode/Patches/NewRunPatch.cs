using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;

[HarmonyPatch(
    typeof(Player),
    "CreateForNewRun",
    new Type[] { typeof(CharacterModel), typeof(UnlockState), typeof(ulong) }
)]
public static class PlayerCreationPatch
{
    static void Postfix(Player __result)
    {
        if (!CardRegistrar.ShouldIgnoreNextCreation())
        {
            ModLog.Info("Initializing for a new run.");
            CardRegistrar.InitializeForNewRun();
            CardRegistrar.LoadInitialDeck(__result.Deck.Cards);
            CombatManager.InitializeForNewRun();
        }   
    }
}

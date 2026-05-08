using HarmonyLib;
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
// [HarmonyPatch(
//     typeof(Player),
//     "PopulateDeck"
// )]
// public static class DeckCreationPatch
// {
//     static void Postfix(Player __instance, IEnumerable<CardModel> cards, bool silent = false)
//     {
//         ModLog.Info("Populating starter deck...");
//         var wasInitialized = CardRegistrar.LoadInitialDeck(cards);

//         if (wasInitialized)
//         {
//             CardRegistrar.InitializeForNewRun();
//             CombatManager.InitializeForNewRun();
//         }
//     }
// }

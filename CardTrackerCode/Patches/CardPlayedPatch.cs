using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
public static class CardPlayedPatch
{
    public static void Postfix(
        CombatState combatState,
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay
    )
    {
        if(LocalContext.IsMe(cardPlay.Card.Owner))
        {
            ModLog.Info($"CardPlayedPatch: Card being played: {cardPlay.Card.Id.Entry}");
            CardRegistrar.RegisterCardPlayed(cardPlay.Card);
        }
    }
}

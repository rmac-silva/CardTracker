using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardDrawn))]
public static class CardDrawnPatch
{
    public static void Postfix(CombatState combatState, PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if(LocalContext.IsMe(card.Owner))
        {
            ModLog.Info($"CardDrawnPatch: Card being drawn: {card.Id.Entry}");
            CardRegistrar.RegisterCardDrawn(card);
        }
    }
}
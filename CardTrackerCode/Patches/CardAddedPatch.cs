using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyCardBeingAddedToDeck))]
public static class CardAddedPatch
{
    public static void Prefix(
        IRunState runState,
        CardModel card,
        List<AbstractModel> modifyingModels
    )
    {
        if(LocalContext.IsMe(card.Owner))
        {    
            ModLog.Info($"CardAddedPatch: Card being added to deck: {card.Id.Entry}");
            CardRegistrar.RegisterCardAdded(card);
        }
    }
}

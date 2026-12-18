using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;

[HarmonyPatch(
    typeof(CardCmd),
    nameof(CardCmd.Upgrade),
    new Type[] { typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle) }
)]
public static class CardUpgradedPatch
{
    public static void Postfix(IEnumerable<CardModel> cards, CardPreviewStyle style)
    {
        foreach (CardModel card in cards)
        {
            CardRegistrar.RegisterCardAdded(card);
        }
    }
}

//Enchanted cards
[HarmonyPatch(
    typeof(CardCmd),
    nameof(CardCmd.Enchant),
    new Type[] { typeof(EnchantmentModel), typeof(CardModel), typeof(decimal) }
)]
public static class CardEnchantedPatch
{
    public static void Postfix(EnchantmentModel enchantment, CardModel card, decimal amount)
    {
        CardRegistrar.RegisterCardAdded(card);
    }
}

[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.AddGeneratedCardsToCombat))]
public static class CardGeneratedPatch
{
    public static void Postfix(
        IEnumerable<CardModel> cards,
        PileType newPileType,
        Player? creator,
        CardPilePosition position = CardPilePosition.Bottom
    )
    {
        foreach (CardModel card in cards)
        {
            if(LocalContext.IsMe(card.Owner))
            {
                CardRegistrar.RegisterCardAdded(card);
            }
        }
    }
}

[HarmonyPatch(
    typeof(CardCmd),
    nameof(CardCmd.Transform),
    new Type[] { typeof(IEnumerable<CardTransformation>), typeof(Rng), typeof(CardPreviewStyle) }
)]
public static class CardTransformedPatch
{
    public static void Postfix(Task<IEnumerable<CardPileAddResult>> __result)
    {
        // The task contains the results we need, but we must wait for it to finish
        __result.ContinueWith(task =>
        {
            if (task.Status == TaskStatus.RanToCompletion)
            {
                foreach (CardPileAddResult res in task.Result)
                {
                    if(!LocalContext.IsMe(res.cardAdded?.Owner))
                    {
                        return;
                    }
                    
                    ModLog.Info(
                        $"CardTransformedPatch: Transformation finished. Registering replacement: {res.cardAdded?.Id.Entry}"
                    );
                    if (res.cardAdded != null)
                    {
                        CardRegistrar.RegisterCardAdded(res.cardAdded);
                    }
                }
            }
            else if (task.IsFaulted)
            {
                ModLog.Error(
                    "CardTransformedPatch: The transformation task failed.",
                    task.Exception
                );
            }
        });
    }
}

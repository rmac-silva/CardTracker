using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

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

//Transformed cards call Hook.ModifyCardBeingAddedToDeck so we should be fine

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

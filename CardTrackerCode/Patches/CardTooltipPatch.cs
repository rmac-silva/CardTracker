using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;

[HarmonyPatch(typeof(NCardHolder), "CreateHoverTips")]
public static class CardTooltipPatch
{
    public static bool Prefix(NCardHolder __instance)
    {
        if (__instance.CardNode != null && __instance.CardNode.Model != null)
        {
            NHoverTipSet nHoverTipSet;


            if (!CardRegistrar.HasCardInfo(__instance.CardNode.Model))
            {
                return true; //If we don't have info on the card, just show the default tooltip
            }

            var modifiedHoverTips = CardRegistrar.ModifyHoverTooltip(__instance.CardNode.Model);

            nHoverTipSet = NHoverTipSet.CreateAndShow(__instance, modifiedHoverTips);
            nHoverTipSet.SetAlignmentForCardHolder(__instance);
            return false;
        }
        else
        {
            ModLog.Error(
                "CardTooltipPatch: CardNode or CardModel is null. Cannot add custom tooltip.",
                new Exception("CardNode or CardModel is null")
            );
            return true;
        }
    }
}

/// Patches the card display in the inspect menu to show the custom tooltips.
[HarmonyPatch(typeof(NInspectCardScreen), "UpdateCardDisplay")]
public static class InspectCardTooltipPatch
{
    //Access private fields _cards and _index from NInspectCardScreen
    private static readonly FieldInfo _card = AccessTools.Field(
        typeof(NInspectCardScreen),
        "_card"
    );
    private static readonly FieldInfo _cards = AccessTools.Field(
        typeof(NInspectCardScreen),
        "_cards"
    );
    private static readonly FieldInfo _index = AccessTools.Field(
        typeof(NInspectCardScreen),
        "_index"
    );
    private static readonly PropertyInfo IsShowingUpgradedCard = AccessTools.Property(
        typeof(NInspectCardScreen),
        "IsShowingUpgradedCard"
    );
    private static readonly FieldInfo _hoverTipRect = AccessTools.Field(typeof(NInspectCardScreen), "_hoverTipRect");

    public static bool Prefix(NInspectCardScreen __instance)
    {
        List<CardModel> _cards = (List<CardModel>)InspectCardTooltipPatch._cards.GetValue(__instance);
        NCard _card = (NCard)InspectCardTooltipPatch._card.GetValue(__instance);
        int _index = (int)InspectCardTooltipPatch._index.GetValue(__instance);
        bool IsShowingUpgradedCard = (bool)InspectCardTooltipPatch.IsShowingUpgradedCard.GetValue(__instance);
        Control _hoverTipRect = (Control)InspectCardTooltipPatch._hoverTipRect.GetValue(__instance);

        if (_cards == null || _index < 0 || _index >= _cards.Count || IsShowingUpgradedCard == null || _card == null || _hoverTipRect == null)
        {
            ModLog.Error(
                "InspectCardTooltipPatch: Unable to access card data. _cards is null or index is out of range.",
                new Exception("Invalid card data access")
            );
            return true; // If we can't access the card data, just proceed with the original method
        }

        

        CardModel cardModel = _cards[_index];
        CardModel cardModel2 = (CardModel)_cards[_index].MutableClone();
        if (IsShowingUpgradedCard)
        {
            if (!cardModel.IsUpgraded && cardModel.IsUpgradable)
            {
                cardModel2.UpgradePreviewType = CardUpgradePreviewType.Deck;
                cardModel2.UpgradeInternal();
            }
            _card.Model = cardModel2;
            _card.ShowUpgradePreview();
        }
        else
        {
            if (cardModel2.IsUpgraded)
            {
                CardCmd.Downgrade(cardModel2);
            }
            _card.Model = cardModel2;
            _card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        }

        if (!CardRegistrar.HasCardInfo(_card.Model))
        {
            return true; //If we don't have info on the card, just show the default tooltip
        }

        var modifiedHoverTips = CardRegistrar.ModifyHoverTooltip(_card.Model);

        NHoverTipSet.Clear();
        NHoverTipSet nHoverTipSet = NHoverTipSet.CreateAndShow(__instance, modifiedHoverTips);
        nHoverTipSet.SetAlignment(_hoverTipRect, HoverTip.GetHoverTipAlignment(__instance));
        return false;
    }
}
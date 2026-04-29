using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

[HarmonyPatch(typeof(NCardHolder), "CreateHoverTips")]
public static class CardTooltipPatch
{
    public static bool Prefix(NCardHolder __instance)
    {
        if (__instance.CardNode != null && __instance.CardNode.Model != null)
        {
            NHoverTipSet nHoverTipSet;

            var baseTooltip = new HoverTip(
                ModelDb.Power<StrengthPower>(),
                "Some test description",
                false
            );

            if (!CardRegistrar.HasCardInfo(__instance.CardNode.Model))
            {
                return true; //If we don't have info on the card, just show the default tooltip
            }

            var newTooltip = baseTooltip with { Id = "CardTracker_CustomTip", IsSmart = false };

            var traverse = Traverse.Create(newTooltip);

            traverse.Property("Title").SetValue("CardTracker");
            traverse
                .Property("Description")
                .SetValue(CardRegistrar.GetCardInfo(__instance.CardNode.Model));
            traverse.Property("Icon").SetValue(null);

            newTooltip = traverse.GetValue<HoverTip>();

            //Add the new tooltip to the list
            var modifiedHoverTips = __instance.CardNode.Model.HoverTips.ToList();
            modifiedHoverTips.Add(newTooltip);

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

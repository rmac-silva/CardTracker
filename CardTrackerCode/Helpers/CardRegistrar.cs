using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using HarmonyLib;
/// <summary>
/// This class will hold a dictionary, containing <CardId, ICardInfo> pairs. It will
/// store the card stats for each card type (Strike, Bash, etc...).
/// This data will then be used by the CardTooltipPatch.
/// </summary>
public static class CardRegistrar
{
    private static Dictionary<string, ICardInfo> cardStats = new Dictionary<string, ICardInfo>();
    private static HashSet<string> activePowers = new HashSet<string>();
    private static HashSet<CardModel> cardsGeneratedThisCombat = new HashSet<CardModel>();

    private static bool _initialized = false;
    private static int _ignoreNextCreation = 0;

    #region Setters

    public static void RegisterCardAdded(CardModel card)
    {
        var lookupId = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        lookupId = card.Enchantment != null ? $"{lookupId}_ENCHANTED" : lookupId;
        cardStats.TryGetValue(lookupId, out ICardInfo? cardInfo);
        if (cardInfo != null)
        {
            if (CombatManager._isInCombat)
            {
                //We're creating a card mid-combat, that already exists. We want to ignore it.
                cardsGeneratedThisCombat.Add(card);
            }

            return; //We already have info on this card or we're in combat. Do nothing.
        }
        else
        {
            if (CombatManager._isInCombat)
            {
                //We're creating a card mid-combat, that already exists. We want to ignore it.
                ModLog.Info(
                    $"[CardAdded] Card {lookupId} added mid-combat, adding to generated cards list to ignore for stats."
                );
                cardsGeneratedThisCombat.Add(card);
                return; //Don't add it to the dictionary
            }

            ModLog.Info($"[CardAdded] Registering new card {lookupId} in stats dictionary.");
            //Register the card as soon as it's added to the deck.
            ICardInfo? newCardInfo = GetNewCardInfo(card);

            if (newCardInfo == null)
            {
                ModLog.Warning(
                    $"[CardAdded] Failed to create card info for card {card.Id.Entry} of type {card.Type}"
                );
                return;
            }

            ModLog.Info(
                $"[CardAdded] Created new card info for card {card.Id.Entry} of type {card.Type}"
            );

            cardStats[lookupId] = newCardInfo;

            //If it's a power, add to the list of active powers to track uptime
            if (cardInfo is PowerCardInfo)
            {
                activePowers.Add(lookupId);
            }
        }
    }

    public static void RegisterCardPlayed(CardModel card)
    {
        var lookupId = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        lookupId = card.Enchantment != null ? $"{lookupId}_ENCHANTED" : lookupId;

        cardStats.TryGetValue(lookupId, out ICardInfo? cardInfo);

        if (cardInfo != null && !WasCardGeneratedThisCombat(card)) //If we have info on this card and it wasn't generated this combats
        {
            cardInfo.TimesPlayed++;

            // Since structs are value types, we need to set the modified struct back to the dictionary
            cardStats[lookupId] = cardInfo;

            //If it's a power, add to the list of active powers to track uptime
            if (cardInfo is PowerCardInfo)
            {
                activePowers.Add(lookupId);
            }
        }
        else
        {
            return; //We don't have info on this card, which means it was added mid-combat
            // //This shouldn't happen because you draw before playing, but still could with things like Hellraiser
            // ICardInfo? newCardInfo = GetNewCardInfo(card);

            // if (newCardInfo == null)
            // {
            //     ModLog.Warning(
            //         $"Failed to create card info for card {card.Id.Entry} of type {card.Type}"
            //     );
            //     return;
            // }

            // ModLog.Info($"[CardPlayed] Created new card info for card {card.Id.Entry} of type {card.Type}");
            // newCardInfo.TimesPlayed = 1;
            // cardStats[lookupId] = newCardInfo;

            // //If it's a power, add to the list of active powers to track uptime
            // if (cardInfo is PowerCardInfo)
            // {
            //     activePowers.Add(lookupId);
            // }
        }
    }

    public static void RegisterCardDrawn(CardModel card)
    {
        var lookupId = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        lookupId = card.Enchantment != null ? $"{lookupId}_ENCHANTED" : lookupId;

        cardStats.TryGetValue(lookupId, out ICardInfo? cardInfo);
        if (cardInfo != null && !WasCardGeneratedThisCombat(card)) //If we have info on this card and it wasn't generated this combat
        {
            cardInfo.TimesDrawn++;

            // Since structs are value types, we need to set the modified struct back to the dictionary
            cardStats[lookupId] = cardInfo;
        }
        else
        {
            return; //We don't have info on this card, which means it was added mid-combat
            // ICardInfo? newCardInfo = GetNewCardInfo(card);

            // if (newCardInfo == null)
            // {
            //     ModLog.Warning(
            //         $"Failed to create card info for card {card.Id.Entry} of type {card.Type}"
            //     );
            //     return;
            // }
            // ModLog.Info($"[CardDrawn] Created new card info for card {card.Id.Entry} of type {card.Type}");
            // newCardInfo.TimesDrawn = 1;
            // cardStats[lookupId] = newCardInfo;
        }
    }

    public static void RegisterRoundAdvanced(int currentRound)
    {
        if (currentRound == 1)
        {
            //Add the initial deck
            return; //Don't update power uptime on the first round, since the combat just started it shouldn't count for uptime purposes
        }
        foreach (var key in cardStats.Keys.ToList())
        {
            if (cardStats[key] is PowerCardInfo powerInfo)
            {
                powerInfo.TotalRoundsPassed++;

                if (activePowers.Contains(key))
                {
                    powerInfo.RoundsActive++;
                }

                cardStats[key] = powerInfo;
            }
        }
    }

    public static void RegisterCombatStarted()
    {
        activePowers.Clear();
        cardsGeneratedThisCombat.Clear();
    }

    public static void LoadInitialDeck(IReadOnlyList<CardModel> cards)
    {
        CombatManager.NotifyCombatEnded(); //Reset the combat state

        List<CardModel> cardModels;
        if (cards == null || cards.Count == 0)
        {
            ModLog.Warning("Initial deck is empty, attempting to load from player context...");
            var player = LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState());
            cardModels = player != null ? player.Deck.Cards.ToList() : new List<CardModel>();
        }
        else
        {
            cardModels = cards.ToList();
        }

        ModLog.Info($"Loading initial deck with {cardModels.Count} cards...");
        try
        {
            foreach (CardModel card in cardModels)
            {
                RegisterCardAdded(card);
            }
        }
        catch (System.Exception e)
        {
            ModLog.Error($"Error loading initial deck.", e);
        }
    }

    #endregion

    #region Getters
    public static string GetCardInfo(CardModel card)
    {
        var cardId = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        cardId = card.Enchantment != null ? $"{cardId}_ENCHANTED" : cardId;

        cardStats.TryGetValue(cardId, out ICardInfo? cardInfo);

        // if (cardInfo == null || (cardInfo.TimesPlayed == 0 && cardInfo.TimesDrawn == 0))
        if (cardInfo == null)
        {
            return "";
        }

        return GetFormattedString(cardInfo);
    }

    public static bool HasCardInfo(CardModel card)
    {
        var lookupId = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        lookupId = card.Enchantment != null ? $"{lookupId}_ENCHANTED" : lookupId;
        cardStats.TryGetValue(lookupId, out ICardInfo? info);

        // if (info == null || (info.TimesPlayed == 0 && info.TimesDrawn == 0))
        if (info == null || WasCardGeneratedThisCombat(card))
        {
            return false;
        }
        else
        {
            return true;
        }
    }

    #endregion

    #region Auxiliary Methods

    private static ICardInfo? GetNewCardInfo(CardModel card)
    {
        switch (card.Type)
        {
            case MegaCrit.Sts2.Core.Entities.Cards.CardType.Attack:
                return new AttackCardInfo();

            case MegaCrit.Sts2.Core.Entities.Cards.CardType.Skill:
                return new SkillCardInfo();

            case MegaCrit.Sts2.Core.Entities.Cards.CardType.Power:
                return new PowerCardInfo();
            default:
                return null;
        }
    }

    private static string GetFormattedString(ICardInfo? cardInfo)
    {
        if (cardInfo == null)
            return "No information available.";

        switch (cardInfo)
        {
            case AttackCardInfo attackInfo:
                return $"Times Played: {attackInfo.TimesPlayed}\nTimes Drawn: {attackInfo.TimesDrawn}\nPlay Rate: {(attackInfo.TimesDrawn > 0 ? ((float)attackInfo.TimesPlayed / attackInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}";

            case SkillCardInfo skillInfo:
                return $"Times Played: {skillInfo.TimesPlayed}\nTimes Drawn: {skillInfo.TimesDrawn}\nPlay Rate: {(skillInfo.TimesDrawn > 0 ? ((float)skillInfo.TimesPlayed / skillInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}";

            case PowerCardInfo powerInfo:
                //TODO - add power uptime
                return $"Times Played: {powerInfo.TimesPlayed}\nTimes Drawn: {powerInfo.TimesDrawn}\nPlay Rate: {(powerInfo.TimesDrawn > 0 ? ((float)powerInfo.TimesPlayed / powerInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}\nPower Uptime: {(powerInfo.TotalRoundsPassed > 0 ? ((float)powerInfo.RoundsActive / powerInfo.TotalRoundsPassed * 100).ToString("F2") + "%" : "N/A")}";

            default:
                return "No information available.";
        }
    }

    private static bool WasCardGeneratedThisCombat(CardModel card)
    {
        return cardsGeneratedThisCombat.Contains(card);
    }

    public static bool ShouldIgnoreNextCreation()
    {
        if (_ignoreNextCreation > 0)
        {
            _ignoreNextCreation--;
            return true;
        }
        return false;
    }

    public static List<IHoverTip> ModifyHoverTooltip(CardModel card)
    {
        var baseTooltip = new HoverTip(
                ModelDb.Power<StrengthPower>(),
                "Some test description",
                false
            );

            var newTooltip = baseTooltip with { Id = "CardTracker_CustomTip", IsSmart = false };

            var traverse = Traverse.Create(newTooltip);

            traverse.Property("Title").SetValue("CardTracker");
            traverse
                .Property("Description")
                .SetValue(CardRegistrar.GetCardInfo(card));
            traverse.Property("Icon").SetValue(null);

            newTooltip = traverse.GetValue<HoverTip>();

            //Add the new tooltip to the list
            var modifiedHoverTips = card.HoverTips.ToList();
            modifiedHoverTips.Add(newTooltip);
            
            return modifiedHoverTips;
    }

    #endregion

    #region Saving & Loading
    public static void InitializeForNewRun()
    {
        if (_initialized)
        {
            return;
        }
        cardStats.Clear();
        activePowers.Clear();
    }

    public static void SaveCache(bool multiplayer)
    {
        if (multiplayer)
        {
            SaveModel.SaveMultiplayerSave(
                cardStats,
                CombatManager._currentCombatID,
                CombatManager._currentRound
            );
        }
        else
        {
            SaveModel.SaveSingleplayerSave(
                cardStats,
                CombatManager._currentCombatID,
                CombatManager._currentRound
            );
        }
    }

    public static void DeleteCache(bool multiplayer)
    {
        if (multiplayer)
        {
            SaveModel.DeleteMultiplayerSave();
        }
        else
        {
            SaveModel.DeleteSingleplayerSave();
        }

        _initialized = false;
        cardStats.Clear();
        activePowers.Clear();
    }

    public static void LoadCacheFromMultiplayerSave()
    {
        var data = SaveModel.LoadMultiplayerSave();

        if (data == null)
        {
            ModLog.Warning("No multiplayer save data found, starting with empty cache.");
            return;
        }

        cardStats = data.CardStats;
        CombatManager.LoadData(data.CurrentCombatID, data.CurrentRound);

        _initialized = true;
    }

    public static void LoadCacheFromSingleplayerSave()
    {
        var data = SaveModel.LoadSingleplayerSave();

        if (data == null)
        {
            ModLog.Warning("No singleplayer save data found, starting with empty cache.");
            return;
        }

        cardStats = data.CardStats;
        CombatManager.LoadData(data.CurrentCombatID, data.CurrentRound);

        _initialized = true;
    }

    public static void SaveRunHistory(long runStartTime)
    {
        SaveModel.SaveRunHistory(cardStats, runStartTime);
    }

    public static void LoadRunHistory(string runString)
    {
        _ignoreNextCreation = 2;

        var data = SaveModel.LoadRunHistory(runString);

        if (data == null)
        {
            ModLog.Warning("No run history save data found for this run, cannot load card stats.");
            return;
        }

        cardStats = data;
    }
    #endregion
}

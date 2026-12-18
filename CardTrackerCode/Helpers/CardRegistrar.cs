using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;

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
        ModLog.Info($"[CardAdded] We are currently in a combat: {CombatManager._isInCombat}.");  
        if (CombatManager._isInCombat)
        {
            ModLog.Info($"[CardAdded] Card {card.Id.Entry} was generated during combat, adding to temporary cards list.");
            cardsGeneratedThisCombat.Add(card);
        }

        var lookupId = GetLookupId(card);

        if (cardStats.ContainsKey(lookupId))
        {
            return;
        }

        ModLog.Info($"[CardAdded] Registering new card {lookupId} in stats dictionary.");
        ICardInfo? newCardInfo = GetNewCardInfo(card);

        if (newCardInfo == null)
        {
            ModLog.Warning(
                $"[CardAdded] Failed to create card info for card {card.Id.Entry} of type {card.Type}"
            );
            return;
        }

        cardStats[lookupId] = newCardInfo;

        //If it's a power, add to the list of active powers to track uptime
        if (newCardInfo is PowerCardInfo)
        {
            activePowers.Add(lookupId);
        }
    }

    public static void RegisterCardPlayed(CardModel card)
    {
        var lookupId = GetLookupId(card);

        cardStats.TryGetValue(lookupId, out ICardInfo? cardInfo);

        if (cardInfo != null) //If we have info on this card and it wasn't generated this combats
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
            return; //We don't have info on this card, ignore-it
        }
    }

    public static void RegisterCardDrawn(CardModel card)
    {
        var lookupId = GetLookupId(card);

        cardStats.TryGetValue(lookupId, out ICardInfo? cardInfo);

        if (cardInfo != null) //If we have info on this card and it wasn't generated this combat
        {
            cardInfo.TimesDrawn++;

            // Since structs are value types, we need to set the modified struct back to the dictionary
            cardStats[lookupId] = cardInfo;
        }
        else
        {
            return; //We don't have info on this card, ignore it.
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
        var cardId = GetLookupId(card);

        cardStats.TryGetValue(cardId, out ICardInfo? cardInfo);

        // if (cardInfo == null || (cardInfo.TimesPlayed == 0 && cardInfo.TimesDrawn == 0))
        if (cardInfo == null)
        {
            return "";
        }

        return GetFormattedString(cardInfo, cardId);
    }

    public static bool HasCardInfo(CardModel card)
    {
        var lookupId = GetLookupId(card);

        cardStats.TryGetValue(lookupId, out ICardInfo? info);

        // if (info == null || (info.TimesPlayed == 0 && info.TimesDrawn == 0))
        if (info == null)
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

    private static string GetLookupId(CardModel card)
    {
        var id = card.IsUpgraded ? $"{card.Id.Entry}_UPGRADED" : card.Id.Entry;
        id = card.Enchantment != null ? $"{id}_ENCHANTED" : id;
        if (WasCardGeneratedThisCombat(card))
        {
            id = $"{id}_TEMPORARY";
        }
        return id;
    }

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

    private static string GetFormattedString(ICardInfo? cardInfo, string cardId)
    {
        if (cardInfo == null)
            return "No information available.";

        switch (cardInfo)
        {
            case AttackCardInfo attackInfo:
                return $"{(cardId.EndsWith("_TEMPORARY") ? "[blue]Temporary[/blue]\n" : "")}Times Played: {attackInfo.TimesPlayed}\nTimes Drawn: {attackInfo.TimesDrawn}\nPlay Rate: {(attackInfo.TimesDrawn > 0 ? ((float)attackInfo.TimesPlayed / attackInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}";

            case SkillCardInfo skillInfo:
                return $"{(cardId.EndsWith("_TEMPORARY") ? "[blue]Temporary[/blue]\n" : "")}Times Played: {skillInfo.TimesPlayed}\nTimes Drawn: {skillInfo.TimesDrawn}\nPlay Rate: {(skillInfo.TimesDrawn > 0 ? ((float)skillInfo.TimesPlayed / skillInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}";

            case PowerCardInfo powerInfo:
                //TODO - add power uptime
                return $"{(cardId.EndsWith("_TEMPORARY") ? "[blue]Temporary[/blue]\n" : "")}Times Played: {powerInfo.TimesPlayed}\nTimes Drawn: {powerInfo.TimesDrawn}\nPlay Rate: {(powerInfo.TimesDrawn > 0 ? ((float)powerInfo.TimesPlayed / powerInfo.TimesDrawn * 100).ToString("F2") + "%" : "N/A")}\nPower Uptime: {(powerInfo.TotalRoundsPassed > 0 ? ((float)powerInfo.RoundsActive / powerInfo.TotalRoundsPassed * 100).ToString("F2") + "%" : "N/A")}";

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
        object boxedTip = new HoverTip(
            ModelDb.Power<StrengthPower>(),
            CardRegistrar.GetCardInfo(card),
            isSmart: false
        );

        var type = typeof(HoverTip);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

        type.GetField("<Id>k__BackingField", flags)?.SetValue(boxedTip, "CardTracker_CustomTip");
        type.GetField("<Title>k__BackingField", flags)?.SetValue(boxedTip, "CardTracker");
        type.GetField("<Icon>k__BackingField", flags)?.SetValue(boxedTip, null);
        type.GetField("<IsSmart>k__BackingField", flags)?.SetValue(boxedTip, false);

        var newTooltip = (HoverTip)boxedTip;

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

using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

public static class CombatManager
{
    public static int _currentRound { get; private set; } = 0;
    public static int _currentCombatID { get; private set; } = 0;
    public static bool _isInCombat { get; private set; } = false;

    public static void InitializeForNewRun()
    {
        _currentRound = 0;
        _currentCombatID = 0;
    }

    public static void NotifyCombatStarted()
    {
        _currentRound = 0;
        _currentCombatID++;
        _isInCombat = true;
        ModLog.Info($"Combat started. Combat ID: {_currentCombatID}");

        CardRegistrar.RegisterCombatStarted();
    }

    public static void NotifyCombatEnded()
    {
        _isInCombat = false;
    }

    public static void AdvanceRound()
    {
        _currentRound++;
        ModLog.Info($"Round {_currentRound} started in combat {_currentCombatID}");

        CardRegistrar.RegisterRoundAdvanced(_currentRound);
    }

    public static void LoadData(int combatId, int round)
    {
        _currentCombatID = combatId;
        _currentRound = round;
        ModLog.Info($"Loaded combat data. Combat ID: {_currentCombatID}, Round: {_currentRound}");
    }

    public static bool IsInCombat()
    {
        return _isInCombat;
    }
}

[HarmonyPatch(typeof(CombatRoom), "EnterInternal", new Type[] { typeof(IRunState), typeof(bool) })]
public static class CombatStartPatch
{
    static void Postfix(CombatRoom __instance, IRunState? runState, bool isRestoringRoomStackBase)
    {
        //Not an elite, not a boss or not a normal monster room, so we shouldn't be in combat
        if (
            __instance.RoomType != RoomType.Elite
            && __instance.RoomType != RoomType.Boss
            && __instance.RoomType != RoomType.Monster
        )
        {
            ModLog.Info("Entered non-combat room, not notifying CombatManager.");
            return;
        }

        ModLog.Info("Entered combat room, notifying CombatManager.");
        CombatManager.NotifyCombatStarted();
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnStart))]
public static class RoundStartPatch
{
    static void Prefix(CombatState combatState, CombatSide side)
    {
        if (side == CombatSide.Player)
        {
            CombatManager.AdvanceRound();
        }
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
public static class CombatEndPatch
{
    static void Prefix(IRunState runState, CombatState? combatState, CombatRoom room)
    {
        CombatManager.NotifyCombatEnded();
    }
}

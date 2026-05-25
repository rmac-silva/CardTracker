using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace CardTracker.CardTrackerCode;

//You're recommended but not required to keep all your code in this package and all your assets in the CardTracker folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "CardTracker";




    public static void Initialize()
    {
        Harmony harmony = new(ModId);

        harmony.PatchAll();
        SaveModel.CleanupOldRunHistory();

        ModLog.Init();
        ModLog.Info("CardTracker initialized successfully.");
    }
}

using aRandomKiwi.KFM;
using HarmonyLib;
using RimWorld;
using Verse;

[HarmonyPatch(typeof(Pawn_TrainingTracker), "TrainingTrackerTickRare")]
public class TrainingTrackerTickRare
{
    [HarmonyPostfix]
    public static void Listener(Pawn ___pawn)
    {
        if (___pawn == null || ___pawn.Faction != Faction.OfPlayer || ___pawn.training == null || Utils.GCKFM == null)
            return;

        Comp_Killing ck = Utils.getCachedCKilling(___pawn);
        if (ck == null)
            return;

        bool hasLearnedKilling = ___pawn.training.HasLearned(Utils.killingTrainingDef);

        if (!hasLearnedKilling && !string.IsNullOrEmpty(ck.KFM_PID))
        {
            Utils.GCKFM.removePackMember(ck.KFM_PID, ___pawn);
            ck.KFM_PID = "";
        }
        else if (hasLearnedKilling && string.IsNullOrEmpty(ck.KFM_PID))
        {
            Utils.GCKFM.addPackMember(Utils.PACK_GREEN, ___pawn);
            ck.KFM_PID = Utils.PACK_GREEN;

            if (Settings.disableKillerBond)
                Utils.removeAnimalBonding(___pawn);
        }
    }
}
using Verse;
using Verse.AI;
using HarmonyLib;
using RimWorld;

namespace aRandomKiwi.KFM
{
    internal class ThinkNode_ConditionalCanDoConstantThinkTreeJobNow_Patch
    {
        [HarmonyPatch(typeof(ThinkNode_ConditionalCanDoConstantThinkTreeJobNow), "Satisfied")]
        public class Satisfied
        {
            [HarmonyPrefix]
            public static bool Replacement(ref bool __result, Pawn pawn)
            {
                // Filtrage ultra-rapide : on ignore immédiatement les humains, ennemis et animaux sauvages
                if (pawn == null || pawn.Faction != Faction.OfPlayer || !pawn.RaceProps.Animal || pawn.Map == null)
                    return true;

                // Comparaison directe de référence Def (zéro comparaison de string)
                if (pawn.CurJob != null && pawn.CurJob.def == Utils.killJobDef)
                {
                    __result = false;
                    return false;
                }

                Comp_Killing ck = Utils.getCachedCKilling(pawn);
                if (ck != null && !string.IsNullOrEmpty(ck.KFM_PID) && Utils.GCKFM != null)
                {
                    if (Find.TickManager.TicksGame - Utils.GCKFM.getLastAffectedEndedGT(pawn.Map, ck.KFM_PID) <= Utils.gtBeforeReturnToRallyPoint)
                    {
                        __result = false;
                        return false;
                    }
                }

                return true;
            }
        }
    }
}
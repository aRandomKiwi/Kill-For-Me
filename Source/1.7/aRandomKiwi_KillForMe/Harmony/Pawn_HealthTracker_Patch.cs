using Verse;
using Verse.AI;
using Verse.AI.Group;
using HarmonyLib;
using RimWorld;

namespace aRandomKiwi.KFM
{
    internal class Pawn_HealthTracker_Patch
    {
        [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
        public class MakeDowned
        {
            [HarmonyPostfix]
            public static void Listener(Pawn_HealthTracker __instance, DamageInfo? dinfo, Hediff hediff)
            {
                if (dinfo == null || dinfo.Value.Instigator == null)
                    return;

                // Cast sécurisé : évite le crash InvalidCastException quand un piège ou une tourelle met un pion à terre
                Pawn pawnDowner = dinfo.Value.Instigator as Pawn;
                if (pawnDowner == null || pawnDowner.Map == null)
                    return;

                if (Settings.isAttackUntilDeathEnabled(pawnDowner))
                    return;

                Comp_Killing ck = Utils.getCachedCKilling(pawnDowner);
                if (ck != null && ck.KFM_affected && Utils.hasLearnedKilling(pawnDowner))
                {
                    Map map = pawnDowner.Map;
                    string PMID = Utils.GCKFM.getPackMapID(map, ck.KFM_PID);

                    if (Settings.allowPackAttackBonus)
                    {
                        Utils.GCKFM.packIncAttackBonus(PMID);
                    }

                    Utils.GCKFM.cancelCurrentPack(map, ck.KFM_PID);
                    Utils.GCKFM.resetAffectedEnemy(PMID, map);
                    Utils.GCKFM.removeForcedAffectedEnemy(PMID);
                    Utils.GCKFM.forceNextCheckEnemy = true;
                }
            }
        }
    }
}

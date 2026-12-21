using Verse;
using HarmonyLib;
using RimWorld;
using System;

namespace aRandomKiwi.KFM
{
    internal class VerbProperties_Patch
    {
        [HarmonyPatch(typeof(VerbProperties), "AdjustedMeleeDamageAmount", new Type[] { typeof(Tool), typeof(Pawn), typeof(Thing), typeof(HediffComp_VerbGiver) })]
        public class AdjustedMeleeDamageAmount
        {
            [HarmonyPostfix]
            public static void Listener(ref float __result, Pawn attacker)
            {
                if (attacker == null || attacker.Map == null || !attacker.RaceProps.Animal)
                    return;

                Comp_Killing ck = Utils.getCachedCKilling(attacker);
                if (ck != null && ck.KFM_affected && Utils.GCKFM != null)
                {
                    float bonus = Utils.GCKFM.getPackAttackBonus(attacker.Map, ck.KFM_PID, attacker);
                    if (bonus != 0f)
                    {
                        __result *= (1f + bonus);
                    }
                }
            }
        }
    }
}
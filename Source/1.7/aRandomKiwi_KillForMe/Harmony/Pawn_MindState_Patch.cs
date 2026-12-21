using System.Collections.Generic;
using System.Linq;
using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace aRandomKiwi.KFM
{
    internal static class Pawn_MindState_Patch
    {
        [HarmonyPatch(typeof(Pawn_MindState), "GetGizmos")]
        public class Pawn_MindState_GetGizmos_Patch
        {
            private static Pawn prevPawn = null;
            private static Comp_Killing ck = null;

            [HarmonyPostfix]
            public static IEnumerable<Gizmo> Listener(IEnumerable<Gizmo> __result, Pawn_MindState __instance)
            {
                // Rendu immédiat des gizmos vanilla sans allocation LINQ
                if (__result != null)
                {
                    foreach (Gizmo g in __result)
                    {
                        yield return g;
                    }
                }

                if (__instance == null || __instance.pawn == null)
                    yield break;

                Pawn pawn = __instance.pawn;

                // Bouton d'attaque forcée sur les ennemis sélectionnés
                if (pawn.HostileTo(Faction.OfPlayer) && !pawn.Downed)
                {
                    yield return new Command_Action
                    {
                        icon = Utils.texForceKill,
                        defaultLabel = "KFM_ForceKillLabel".Translate(),
                        defaultDesc = "KFM_ForceKillDesc".Translate(),
                        action = delegate ()
                        {
                            Utils.GCKFM.showFloatMenuForceKill(pawn);
                        }
                    };
                }

                if (prevPawn != pawn)
                {
                    prevPawn = pawn;
                    ck = Utils.getCachedCKilling(pawn);
                }

                if (ck == null || !ck.killEnabled() || !Utils.hasLearnedKilling(pawn))
                    yield break;

                // Bouton de changement de meute (si non-roi)
                if (!string.IsNullOrEmpty(ck.KFM_PID) && !ck.KFM_isKing)
                {
                    Material iconMat = Utils.getPackTexture(ck.KFM_PID);
                    Texture2D icon = iconMat != null ? (Texture2D)iconMat.mainTexture : null;

                    yield return new Command_Action
                    {
                        icon = icon,
                        defaultLabel = "",
                        defaultDesc = "",
                        action = delegate ()
                        {
                            if (pawn == null)
                                return;

                            List<FloatMenuOption> opts = new List<FloatMenuOption>();
                            for (int i = 0; i < Utils.PACKS.Length; i++)
                            {
                                string PID = Utils.PACKS[i];
                                opts.Add(new FloatMenuOption(("KFM_" + PID + "ColorLib").Translate(), delegate
                                {
                                    List<object> receptors = Find.Selector.SelectedObjects;
                                    if (receptors == null)
                                        return;

                                    for (int j = 0; j < receptors.Count; j++)
                                    {
                                        Pawn cpawn = receptors[j] as Pawn;
                                        if (cpawn == null || cpawn.Faction == null || !cpawn.Faction.IsPlayer)
                                            continue;

                                        Comp_Killing cck = Utils.getCachedCKilling(cpawn);
                                        if (cck == null || !cck.killEnabled() || !Utils.hasLearnedKilling(cpawn))
                                            continue;

                                        if (cck.KFM_isWarrior)
                                        {
                                            Utils.GCKFM.unsetPackWarrior(cpawn);
                                        }
                                        if (cck.KFM_isKing)
                                        {
                                            Messages.Message("KFM_cannotChangeKingPack".Translate(cpawn.LabelCap), MessageTypeDefOf.NeutralEvent);
                                            continue;
                                        }

                                        Utils.GCKFM.cancelCurrentPackMemberJob(cpawn);
                                        Utils.GCKFM.cancelCurrentPackMemberGroupJob(cpawn);

                                        Utils.GCKFM.removePackMember(cck.KFM_PID, cpawn);
                                        Utils.GCKFM.addPackMember(PID, cpawn);
                                        cck.KFM_PID = PID;
                                    }
                                }, MenuOptionPriority.Default, null, null, 0f, null, null));
                            }

                            Find.WindowStack.Add(new FloatMenu(opts, ""));
                        }
                    };
                }

                // Définition manuelle du roi
                if (Settings.allowManualKingSet && !ck.KFM_isKing)
                {
                    yield return new Command_Action
                    {
                        icon = Utils.texManualKing,
                        defaultLabel = "KFM_ManualKingSetLabel".Translate(),
                        defaultDesc = "KFM_ManualKingSetDesc".Translate(),
                        action = delegate ()
                        {
                            Utils.GCKFM.unsetPackKing(ck.KFM_PID);
                            Utils.GCKFM.setPackKing(ck.KFM_PID, pawn);
                        }
                    };
                }

                // Transfert du statut de roi
                if (ck.KFM_isKing)
                {
                    yield return new Command_Action
                    {
                        icon = Utils.texTransfertKing,
                        defaultLabel = "KFM_TransfertKing".Translate(),
                        defaultDesc = "KFM_TransfertKingDesc".Translate(),
                        action = delegate ()
                        {
                            List<FloatMenuOption> opts = new List<FloatMenuOption>();
                            for (int i = 0; i < Utils.PACKS.Length; i++)
                            {
                                string PID = Utils.PACKS[i];
                                List<Pawn> cpack = Utils.GCKFM.getPack(PID);
                                if (cpack == null || PID == ck.KFM_PID || cpack.Count <= 1)
                                    continue;

                                opts.Add(new FloatMenuOption(("KFM_" + PID + "ColorLib").Translate(), delegate
                                {
                                    Utils.GCKFM.reassignKing(ck.KFM_PID, PID);
                                }, MenuOptionPriority.Default, null, null, 0f, null, null));
                            }

                            Find.WindowStack.Add(new FloatMenu(opts, ""));
                        }
                    };
                }

                // Désignateur de cible
                yield return new Designator_TargetToKill(ck.KFM_PID);

                // Annulation de la mobilisation en cours (plus de double Concat)
                Thing affectedEnemy = Utils.GCKFM.getAffectedEnemy(pawn.Map, ck.KFM_PID);
                if (affectedEnemy != null)
                {
                    yield return new Command_Action
                    {
                        icon = Utils.texCancelKill,
                        defaultLabel = "KFM_ForceCancelKillLabel".Translate(),
                        defaultDesc = "KFM_ForceCancelKillDesc".Translate(),
                        action = delegate ()
                        {
                            if (pawn != null && pawn.Map != null)
                            {
                                Comp_Killing ck2 = Utils.getCachedCKilling(pawn);
                                if (ck2 != null && affectedEnemy != null)
                                {
                                    if (Utils.GCKFM.isHalfOfPackNearEachOther(pawn.Map, ck2.KFM_PID))
                                    {
                                        Utils.GCKFM.setLastAffectedEndedGT(Utils.GCKFM.getPackMapID(pawn.Map, ck2.KFM_PID), Find.TickManager.TicksGame);
                                    }

                                    string optText2 = ("KFM_PackColor" + ck2.KFM_PID).Translate();
                                    Utils.GCKFM.cancelCurrentPack(pawn.Map, ck2.KFM_PID);
                                    Messages.Message("KFM_ForceDeallocateOK".Translate(optText2.CapitalizeFirst(), affectedEnemy.LabelCap), MessageTypeDefOf.NeutralEvent, false);
                                }
                            }
                        }
                    };
                }

                // Regroupement de meute
                if (!Settings.disallowPackGroupMode && (!Settings.allowPackGroupModeOnlyIfKing || Utils.GCKFM.packHasKing(ck.KFM_PID)))
                {
                    yield return new Designator_GroupToPoint(ck.KFM_PID, delegate (IntVec3 pos)
                    {
                        Utils.GCKFM.enablePackGroupMode(ck.KFM_PID, pawn.Map, pos);
                        return true;
                    });

                    if (Utils.GCKFM.isPackInGroupMode(pawn.Map, ck.KFM_PID))
                    {
                        yield return new Command_Action
                        {
                            icon = Utils.texCancelRegroup,
                            defaultLabel = "KFM_CancelRegroupLabel".Translate(),
                            defaultDesc = "KFM_CancelRegroupDesc".Translate(),
                            action = delegate ()
                            {
                                if (pawn.Map != null)
                                {
                                    if (Utils.GCKFM.isHalfOfPackNearEachOther(pawn.Map, ck.KFM_PID))
                                    {
                                        Utils.GCKFM.setLastAffectedEndedGT(Utils.GCKFM.getPackMapID(pawn.Map, ck.KFM_PID), Find.TickManager.TicksGame);
                                    }
                                    Utils.GCKFM.disableGroupMode(ck.KFM_PID, pawn.Map);
                                }
                            }
                        };
                    }
                }
            }
        }

        [HarmonyPatch(typeof(Pawn_MindState), "StartFleeingBecauseOfPawnAction")]
        public class StartFleeingBecauseOfPawnAction
        {
            private static readonly List<Thing> tmpThreats = new List<Thing>(1);

            [HarmonyPrefix]
            public static bool Replacement(Pawn_MindState __instance, Thing instigator)
            {
                if (__instance == null || __instance.pawn == null)
                    return true;

                Pawn pawn = __instance.pawn;
                Comp_Killing ck = Utils.getCachedCKilling(pawn);
                if ((pawn.CurJob != null && pawn.CurJob.def.defName == Utils.killJob)
                    || (ck != null && pawn.Map != null
                        && Find.TickManager.TicksGame - Utils.GCKFM.getLastAffectedEndedGT(pawn.Map, ck.KFM_PID) <= Utils.gtBeforeReturnToRallyPoint))
                {
                    if (!Settings.preventFleeWhenHit && instigator != null)
                    {
                        tmpThreats.Clear();
                        tmpThreats.Add(instigator);
                        IntVec3 fleeDest = CellFinderLoose.GetFleeDest(pawn, tmpThreats, pawn.Position.DistanceTo(instigator.Position) + 14f);
                        tmpThreats.Clear();

                        if (fleeDest != pawn.Position)
                        {
                            pawn.jobs.StartJob(new Job(JobDefOf.Flee, fleeDest, instigator), JobCondition.InterruptOptional, null, false, true, null, null, false);
                        }
                    }
                    return false;
                }

                return true;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace aRandomKiwi.KFM
{
    public class JobDriver_GroupToPoint : JobDriver
    {
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<int>(ref this.mapUID, "KFM_GTP_mapUID", -1, false);
            Scribe_Values.Look<IntVec3>(ref this.groupPoint, "KFM_GTP_groupPoint", default(IntVec3), false);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            mapUID = this.pawn.Map.uniqueID;
            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (ck != null)
            {
                ck.KFM_affected = true;
            }

            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            base.AddFinishAction(delegate
            {
                if (base.Map != null)
                {
                    base.Map.attackTargetsCache.UpdateTarget(this.pawn);
                }
                OnEndKillingTarget();
            });

            this.rotateToFace = TargetIndex.C;
            this.job.playerForced = true;

            Map cmap = null;
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                if (Find.Maps[i].uniqueID == mapUID)
                {
                    cmap = Find.Maps[i];
                    break;
                }
            }

            Comp_Killing ck = Utils.getCachedCKilling(pawn);
            if (cmap == null || ck == null)
            {
                yield break;
            }

            PMID = Utils.GCKFM.getPackMapID(cmap, ck.KFM_PID);

            Toil updatePos = new Toil();
            Toil gotoWaitingPoint = Toils_Goto
                .GotoCell(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOn(OnEndGroupMode)
                .JumpIf(delegate
                {
                    if (Find.TickManager.TicksGame % 100 == 0)
                    {
                        IntVec3 point = Utils.GCKFM.getGroupPoint(PMID);
                        return !groupPoint.Equals(point);
                    }
                    return false;
                }, updatePos);

            yield return gotoWaitingPoint;

            Toil setSkin = new Toil();
            setSkin.initAction = delegate
            {
                pawn.Rotation = Rot4.South;
            };
            yield return setSkin;
            yield return Toils_General.Wait(35, TargetIndex.None).FailOn(OnEndGroupMode);

            updatePos.initAction = delegate
            {
                IntVec3 point = Utils.GCKFM.getGroupPoint(PMID);
                if (!OnEndGroupMode() && !groupPoint.Equals(point) && point.x >= 0)
                {
                    IntVec3 pointDec = point;
                    Utils.setRandomChangeToVector(ref pointDec, 0, 4);
                    groupPoint = point;

                    this.job.targetA = new LocalTargetInfo(CellFinder.RandomSpawnCellForPawnNear(pointDec, cmap));
                    this.JumpToToil(gotoWaitingPoint);
                }
            };
            yield return updatePos;
            yield return Toils_Jump.Jump(setSkin);
        }

        public bool OnEndGroupMode()
        {
            // Lecture directe via PMID déjà mis en cache (zéro allocation de string par tick)
            if (!string.IsNullOrEmpty(this.PMID))
            {
                return !Utils.GCKFM.isPackInGroupMode(this.PMID);
            }

            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (ck == null || pawn.Map == null)
                return true;

            return !Utils.GCKFM.isPackInGroupMode(pawn.Map, ck.KFM_PID);
        }

        private void OnEndKillingTarget()
        {
            Comp_Killing ck = Utils.getCachedCKilling(this.pawn);
            if (ck != null)
            {
                ck.KFM_affected = false;
            }
        }

        public int mapUID = 0;
        public IntVec3 groupPoint;
        public IntVec3 groupPointDec;
        public bool manualStop = false;
        public string PMID;

        public const TargetIndex TargetInd = TargetIndex.A;
        private const TargetIndex CorpseInd = TargetIndex.A;
    }
}
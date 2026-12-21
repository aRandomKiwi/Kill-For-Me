using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace aRandomKiwi.KFM
{
    internal class JobGiver_EnemyKill : ThinkNode_JobGiver
    {
        public override ThinkNode DeepCopy(bool resolve = true)
        {
            JobGiver_EnemyKill obj = (JobGiver_EnemyKill)base.DeepCopy(resolve);
            obj.alone = this.alone;
            obj.manualCall = this.manualCall;
            obj.selectedWaitingPoint = this.selectedWaitingPoint;
            obj.selectedWaitingPoint2 = this.selectedWaitingPoint2;
            obj.target = this.target;
            return obj;
        }

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || target == null)
                return null;

            Comp_Killing ch = Utils.getCachedCKilling(pawn);
            if (ch == null || !ch.killEnabled())
                return null;

            if (!alone)
            {
                ch.KFM_waitingPoint = selectedWaitingPoint;
                ch.KFM_waitingPoint2 = selectedWaitingPoint2;
            }
            else
            {
                ch.KFM_waitingPoint.x = -1;
            }

            Job job = JobMaker.MakeJob(Utils.killJobDef, target);
            job.killIncappedTarget = Settings.isAttackUntilDeathEnabled(pawn);
            return job;
        }

        public bool alone = false;
        public bool manualCall = false;
        public IntVec3 selectedWaitingPoint;
        public IntVec3 selectedWaitingPoint2;
        public Thing target;
    }
}
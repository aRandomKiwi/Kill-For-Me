using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;
using Verse.Sound;

namespace aRandomKiwi.KFM
{
    public class Designator_TargetToKill : Designator
    {
        public Designator_TargetToKill(string PID)
        {
            this.PID = PID;
            this.defaultLabel = "KFM_ForceKillPackContextLabel".Translate();
            this.defaultDesc = "KFM_ForceKillPackContextLabel".Translate();
            this.soundDragSustain = SoundDefOf.Designate_DragAreaDelete;
            this.soundDragChanged = null;
            this.soundSucceeded = SoundDefOf.Designate_ZoneDelete;
            this.useMouseIcon = true;
            this.icon = Utils.texForceKill;
            this.hotKey = KeyBindingDefOf.Misc4;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            Map map = base.Map;
            if (map == null || !c.InBounds(map) || c.Fogged(map))
            {
                return false;
            }

            List<Thing> thingList = c.GetThingList(map);
            for (int i = 0; i < thingList.Count; i++)
            {
                if (this.CanDesignateThing(thingList[i]).Accepted)
                {
                    return true;
                }
            }

            return "KFM_DesignatorKillNeedSelectKillable".Translate();
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            if (t == null || t.Map == null || !Utils.isValidEnemy(t))
                return false;

            // Cache du résultat CanReach pendant 30 ticks pour éviter les chutes de FPS au survol
            int currentTick = Find.TickManager.TicksGame;
            if (t == lastCheckedThing && (currentTick - lastCheckTick) < 30)
            {
                return lastCanReach;
            }

            lastCheckedThing = t;
            lastCheckTick = currentTick;
            lastCanReach = Utils.GCKFM.canPackMembersReach(t.Map, PID, t.Position);

            return lastCanReach;
        }

        public override bool DragDrawMeasurements
        {
            get { return false; }
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            this.pos = c;
            this.cmap = base.Map;
            this.target = null;

            if (this.cmap != null && !c.Fogged(this.cmap))
            {
                List<Thing> thingList = c.GetThingList(this.cmap);
                for (int i = 0; i < thingList.Count; i++)
                {
                    if (this.CanDesignateThing(thingList[i]).Accepted)
                    {
                        this.target = thingList[i];
                        break;
                    }
                }
            }
        }

        protected override void FinalizeDesignationSucceeded()
        {
            base.FinalizeDesignationSucceeded();

            if (target == null || target.Map == null)
                return;

            if (Utils.GCKFM.isHalfOfPackNearEachOther(target.Map, PID))
            {
                string PMID = Utils.GCKFM.getPackMapID(target.Map, PID);
                Utils.GCKFM.setLastAffectedEndedGT(PMID, Find.TickManager.TicksGame);
            }

            Utils.GCKFM.forceNextCheckEnemy = true;
            Utils.GCKFM.manualAllocatePack(PID, target);

            SoundDefOf.DraftOn.PlayOneShotOnCamera(null);
            if (cmap != null)
            {
                FleckMaker.ThrowDustPuffThick(pos.ToVector3Shifted(), cmap, 4.0f, Color.red);
            }
        }

        private IntVec3 pos;
        private Thing target;
        private Map cmap;
        private string PID;

        private Thing lastCheckedThing = null;
        private int lastCheckTick = -999;
        private bool lastCanReach = false;
    }
}

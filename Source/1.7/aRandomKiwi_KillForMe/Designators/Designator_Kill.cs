using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;

namespace aRandomKiwi.KFM
{
    public class Designator_Kill : Designator
    {
        protected override DesignationDef Designation
        {
            get { return Utils.killDesignationDef; }
        }

        public Designator_Kill()
        {
            this.defaultLabel = "KFM_DesignatorKillLabel".Translate();
            this.defaultDesc = "KFM_DesignatorKillDesc".Translate();
            this.icon = ContentFinder<Texture2D>.Get("UI/Designators/KillDesignation", true);
            this.soundDragSustain = SoundDefOf.Designate_DragStandard;
            this.soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            this.useMouseIcon = true;
            this.soundSucceeded = SoundDefOf.Designate_Claim;
            this.hotKey = KeyBindingDefOf.Misc7;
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

        public override void DesignateSingleCell(IntVec3 loc)
        {
            Map map = base.Map;
            if (map == null || loc.Fogged(map))
                return;

            List<Thing> thingList = loc.GetThingList(map);
            for (int i = 0; i < thingList.Count; i++)
            {
                Thing t = thingList[i];
                if (this.CanDesignateThing(t).Accepted)
                {
                    this.DesignateThing(t);
                }
            }
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            if (t != null && Utils.isValidEnemy(t) && base.Map.designationManager.DesignationOn(t, this.Designation) == null)
            {
                return true;
            }
            return false;
        }

        public override void DesignateThing(Thing t)
        {
            base.Map.designationManager.RemoveAllDesignationsOn(t, false);
            base.Map.designationManager.AddDesignation(new Designation(t, this.Designation));
        }

        protected override void FinalizeDesignationSucceeded()
        {
            base.FinalizeDesignationSucceeded();
            if (Utils.GCKFM != null)
            {
                Utils.GCKFM.forceNextCheckEnemy = true;
            }
        }
    }
}

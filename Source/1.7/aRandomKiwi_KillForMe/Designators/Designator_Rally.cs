using System;
using UnityEngine;
using Verse;
using RimWorld;

namespace aRandomKiwi.KFM
{
    public class Designator_Rally : Designator
    {
        public Designator_Rally()
        {
            this.defaultLabel = "KFM_DesignatorRallyLabel".Translate();
            this.defaultDesc = "KFM_DesignatorRallyDesc".Translate();
            this.soundDragSustain = SoundDefOf.Designate_DragAreaDelete;
            this.soundDragChanged = null;
            this.soundSucceeded = SoundDefOf.Designate_ZoneDelete;
            this.useMouseIcon = true;
            this.icon = ContentFinder<Texture2D>.Get("UI/Designators/Flag", true);
            this.hotKey = KeyBindingDefOf.Misc4;
        }

        public override void SelectedUpdate()
        {
            base.SelectedUpdate();
            this.drawCircle(UI.MouseCell());

            Map map = base.Map;
            if (map != null && Utils.GCKFM != null)
            {
                IntVec3 cur = Utils.GCKFM.getRallyPoint(map.GetUniqueLoadID());
                if (cur.x >= 0)
                {
                    this.drawCircle(cur);
                }
            }
        }

        private void drawCircle(IntVec3 pos)
        {
            DrawUtils.DrawRadiusRingEx(pos, 6f);
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 sq)
        {
            if (base.Map == null || !sq.InBounds(base.Map))
            {
                return false;
            }
            return true;
        }

        public override bool DragDrawMeasurements
        {
            get { return false; }
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            this.pos = c;
            this.cmap = base.Map;
        }

        protected override void FinalizeDesignationSucceeded()
        {
            base.FinalizeDesignationSucceeded();

            if (cmap != null && Utils.GCKFM != null)
            {
                Utils.GCKFM.setRallyPoint(cmap.GetUniqueLoadID(), pos);
            }

            // Nettoyage des deux caches de zone (standard et étendu)
            Utils.cachedRallyRect = new CellRect(-1, -1, 0, 0);
            Utils.cachedExtendedRallyRect = new CellRect(-1, -1, 0, 0);
        }

        private IntVec3 pos;
        private Map cmap;
    }
}

using System;
using Verse;
using Verse.AI;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace aRandomKiwi.KFM
{
    public class Comp_Killing : ThingComp
    {
        public CompProps_Killing Props
        {
            get
            {
                return (CompProps_Killing)this.props;
            }
        }

        /*
         * Check if the kill is allowed for the animal (Zéro allocation de string)
         */
        public bool killEnabled()
        {
            Map map = parent.Map;
            return KFM_killState && map != null && Utils.GCKFM != null && Utils.GCKFM.hasRallyPoint(map.uniqueID);
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            if (killEnabled())
            {
                Pawn pawn = (Pawn)parent;
                if (pawn.pather != null && pawn.pather.curPath != null)
                {
                    pawn.pather.curPath.DrawPath(pawn);
                }
                if (pawn.jobs != null)
                {
                    pawn.jobs.DrawLinesBetweenTargets();
                }
            }
        }

        public override void PostDraw()
        {
            if (string.IsNullOrEmpty(this.KFM_PID) || Settings.hidePackIcon)
                return;

            if (!killEnabled())
                return;

            Vector3 basePos = this.parent.TrueCenter();
            basePos.x += this.parent.def.size.x * 0.5f;
            float baseAltitude = Altitudes.AltitudeFor(AltitudeLayer.MetaOverlays);

            // Pack warrior
            if (KFM_isWarrior && Settings.allowPackAttackBonus)
            {
                Vector3 warriorPos = basePos;
                warriorPos.y = baseAltitude + 0.28124f;
                warriorPos.z += 1.3f;
                Graphics.DrawMesh(MeshPool.plane10, warriorPos, Quaternion.identity, Utils.texWarrior, 0);
            }

            // Pack icon
            Material packAvatar = Utils.getPackTexture(KFM_PID);
            if (packAvatar != null)
            {
                Vector3 avatarPos = basePos;
                avatarPos.y = baseAltitude + 0.28125f;
                avatarPos.z += 1.2f;
                Graphics.DrawMesh(MeshPool.plane08, avatarPos, Quaternion.identity, packAvatar, 0);
            }

            // Pack king crown
            if (KFM_isKing && Settings.allowPackAttackBonus)
            {
                Vector3 crownPos = basePos;
                crownPos.y = baseAltitude + 0.28127f;
                crownPos.z += 1.6f;
                Graphics.DrawMesh(MeshPool.plane08, crownPos, Quaternion.identity, Utils.texCrown, 0);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look<bool>(ref this.KFM_isKing, "KFM_isKing", false, false);
            Scribe_Values.Look<bool>(ref this.KFM_isWarrior, "KFM_isWarrior", false, false);
            Scribe_Values.Look<int>(ref this.KFM_nbKilled, "KFM_nbKilled", 0, false);
            Scribe_Values.Look<bool>(ref this.KFM_killState, "KFM_killState", true, false);
            Scribe_Values.Look<string>(ref this.KFM_PID, "KFM_PID", "", false);
            Scribe_Values.Look<bool>(ref this.KFM_affected, "KFM_affected", false, false);
            Scribe_Values.Look<bool>(ref this.KFM_arrivedToWaitingPoint, "KFM_ArrivedToWaitingPoint", false, false);
            Scribe_Values.Look<IntVec3>(ref this.KFM_waitingPoint, "KFM_WaitingPoint", new IntVec3(-1, -1, -1), false);
            Scribe_Values.Look<IntVec3>(ref this.KFM_waitingPoint2, "KFM_WaitingPoint2", new IntVec3(-1, -1, -1), false);
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!string.IsNullOrEmpty(KFM_PID) && Utils.GCKFM != null)
            {
                Utils.GCKFM.addPackMember(KFM_PID, (Pawn)parent);
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (!string.IsNullOrEmpty(KFM_PID) && Utils.GCKFM != null)
            {
                Utils.GCKFM.addPackMember(KFM_PID, (Pawn)parent);
            }
        }

        public override string CompInspectStringExtra()
        {
            if (parent.Map == null || string.IsNullOrEmpty(KFM_PID) || !Utils.hasLearnedKilling((Pawn)parent))
                return "";

            StringBuilder ret = new StringBuilder();
            string PMID = Utils.GCKFM.getPackMapID(parent.Map, KFM_PID);

            // Display bonus attack point if applicable
            if (Settings.allowPackAttackBonus)
            {
                float bonusAttack = 0.0f;
                float bonus = Utils.GCKFM.getPackAttackBonus(parent.Map, KFM_PID, null, true);
                if (bonus != 0f)
                {
                    int expireGTE = Utils.GCKFM.getPackAttackBonusGTE(parent.Map, KFM_PID);
                    int diff = expireGTE - Find.TickManager.TicksGame;

                    if (diff < 0)
                        ret.Append("KFM_PackBonusAttackInspectStringExpired".Translate((int)(bonus * 100)));
                    else
                        ret.Append("KFM_PackBonusAttackInspectString".Translate((int)(bonus * 100), Utils.TranslateTicksToTextIRLSeconds(diff)));
                }

                // Total display if applicable (kings points)
                if (Utils.GCKFM.packHasKing(KFM_PID))
                {
                    bonusAttack = Utils.GCKFM.getPackKingBonusAttack(KFM_PID);
                    if (ret.Length > 0)
                        ret.Append("\n");
                    ret.Append("KFM_PackKingBonusAttackInspectString".Translate((int)(bonusAttack * 100)).CapitalizeFirst());
                }

                // If member has a king OR is a king OR is a warrior, display total points
                if (KFM_isKing || KFM_isWarrior || Utils.GCKFM.packHasKing(KFM_PID))
                {
                    if (KFM_isKing)
                    {
                        bonusAttack += Settings.kingAttackBonus;
                    }
                    else if (KFM_isWarrior)
                    {
                        bonusAttack += Settings.warriorAttackBonus;
                    }

                    if (ret.Length > 0)
                        ret.Append("\n");
                    ret.Append("KFM_PackBonusAttackTotalInspectString".Translate((int)((bonusAttack + bonus) * 100)).CapitalizeFirst());
                }

                // If king, display number of enemies to kill before next level
                if (KFM_isKing)
                {
                    if (ret.Length > 0)
                        ret.Append("\n");
                    ret.Append("KFM_PackKingBonusAttackEnemyToKillBeforeNextReward".Translate(Utils.GCKFM.getPackKingNbEnemyToKillBeforeNextReward(KFM_PID)).CapitalizeFirst());
                }

                // If king or warrior, display counter of enemies killed
                if (KFM_isWarrior || KFM_isKing)
                {
                    if (ret.Length > 0)
                        ret.Append("\n");
                    ret.Append("KFM_PackBonusAttackNbKilledEnemiesInspectString".Translate(KFM_nbKilled).CapitalizeFirst());
                }
            }

            // If pack icon hidden, display in text
            if (Settings.hidePackIcon)
            {
                if (ret.Length > 0)
                    ret.Append("\n");

                if (KFM_isKing)
                {
                    ret.Append("KFM_PackKingOf".Translate(("KFM_PackColor" + KFM_PID).Translate()));
                }
                else
                {
                    ret.Append(("KFM_PackColor" + KFM_PID).Translate().CapitalizeFirst());
                }
            }

            // If animal affected and not in grouping mode
            if (KFM_affected && !Utils.GCKFM.isPackInGroupMode(PMID))
            {
                bool arrived = Utils.GCKFM.isPackArrivedToWaitingPoint(PMID);
                if (!arrived)
                {
                    if (ret.Length > 0)
                        ret.Append("\n");

                    if (!KFM_arrivedToWaitingPoint)
                        ret.Append("KFM_JoiningPackToKill".Translate());
                    else
                        ret.Append("KFM_WaintingForOtherToKill".Translate());
                }
            }

            return ret.ToString();
        }

        /*
         * Increment number of enemies killed by the parent
         */
        public void incNbKilledEnemy()
        {
            KFM_nbKilled++;
            if (!KFM_isWarrior && KFM_nbKilled >= Settings.warriorNbToKill)
            {
                KFM_isWarrior = true;
            }
        }

        public bool KFM_isKing = false;
        public bool KFM_isWarrior = false;
        public bool KFM_arrivedToWaitingPoint = false;
        public int KFM_nbKilled = 0;
        public IntVec3 KFM_waitingPoint = new IntVec3(-1, -1, -1);
        public IntVec3 KFM_waitingPoint2 = new IntVec3(-1, -1, -1);

        public IntVec3 KFM_groupWaitingPoint = new IntVec3(-1, -1, -1);
        public IntVec3 KFM_groupWaitingPointDec = new IntVec3(-1, -1, -1);

        public bool KFM_affected = false;
        public bool KFM_killState = true;
        public string KFM_PID = "";
    }
}
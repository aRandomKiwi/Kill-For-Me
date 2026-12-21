using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;

namespace aRandomKiwi.KFM
{
    public class PawnColumnWorker_Pack : PawnColumnWorker
    {
        // Délégués statiques réutilisés (zéro allocation par frame)
        private static readonly Func<Pawn, string> cachedGetPayload = PackSelectButton_GetPackName;
        private static readonly Func<Pawn, IEnumerable<Widgets.DropdownMenuElement<string>>> cachedMenuGenerator = PackSelectButton_GenerateMenu;

        // Cache des libellés traduits et tronqués pour éviter .Translate() + .Truncate() à 60 FPS
        private static readonly Dictionary<string, string> cachedLabels = new Dictionary<string, string>();
        private static float lastCachedWidth = -1f;

        protected override GameFont DefaultHeaderFont
        {
            get { return GameFont.Tiny; }
        }

        public override int GetMinWidth(PawnTable table)
        {
            return Mathf.Max(base.GetMinWidth(table), 100);
        }

        public override int GetOptimalWidth(PawnTable table)
        {
            return Mathf.Clamp(170, this.GetMinWidth(table), this.GetMaxWidth(table));
        }

        public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
        {
            if (pawn == null || !this.CanAssignPack(pawn))
                return;

            Comp_Killing ck = Utils.getCachedCKilling(pawn);
            if (ck == null || string.IsNullOrEmpty(ck.KFM_PID))
                return;

            Rect rect2 = rect.ContractedBy(2f);
            string buttonLabel = GetCachedButtonLabel(ck.KFM_PID, ck.KFM_isKing, ck.KFM_isWarrior, rect.width);

            Widgets.Dropdown<Pawn, string>(rect2, pawn, cachedGetPayload, cachedMenuGenerator, buttonLabel, null, buttonLabel, null, null, false);
        }

        private static string GetCachedButtonLabel(string pid, bool isKing, bool isWarrior, float width)
        {
            if (Mathf.Abs(width - lastCachedWidth) > 0.5f)
            {
                cachedLabels.Clear();
                lastCachedWidth = width;
            }

            string cacheKey = pid + (isKing ? "_K" : (isWarrior ? "_W" : "_N"));
            string result;
            if (!cachedLabels.TryGetValue(cacheKey, out result))
            {
                string part = "";
                if (isKing)
                    part = " (" + "KFM_KingText".Translate() + ")";
                else if (isWarrior)
                    part = " (" + "KFM_WarriorText".Translate() + ")";

                result = ("KFM_" + pid + "ColorLib").Translate().Truncate(width, null) + part;
                cachedLabels[cacheKey] = result;
            }
            return result;
        }

        public override int Compare(Pawn a, Pawn b)
        {
            int valueToCompare = this.GetValueToCompare1(a);
            int valueToCompare2 = this.GetValueToCompare1(b);
            if (valueToCompare != valueToCompare2)
            {
                return valueToCompare.CompareTo(valueToCompare2);
            }
            return this.GetValueToCompare2(a).CompareTo(this.GetValueToCompare2(b));
        }

        private bool CanAssignPack(Pawn pawn)
        {
            return pawn != null && Utils.hasLearnedKilling(pawn);
        }

        private int GetValueToCompare1(Pawn pawn)
        {
            if (!this.CanAssignPack(pawn))
                return 0;

            Comp_Killing ck = Utils.getCachedCKilling(pawn);
            return ck == null ? 1 : 2;
        }

        private string GetValueToCompare2(Pawn pawn)
        {
            Comp_Killing ck = Utils.getCachedCKilling(pawn);
            if (ck != null && !string.IsNullOrEmpty(ck.KFM_PID))
            {
                return ("KFM_" + ck.KFM_PID + "ColorLib").Translate();
            }
            return string.Empty;
        }

        private static string PackSelectButton_GetPackName(Pawn pet)
        {
            Comp_Killing ck = Utils.getCachedCKilling(pet);
            if (ck != null && !string.IsNullOrEmpty(ck.KFM_PID))
                return ("KFM_" + ck.KFM_PID + "ColorLib").Translate();

            return "";
        }

        private static IEnumerable<Widgets.DropdownMenuElement<string>> PackSelectButton_GenerateMenu(Pawn p)
        {
            Comp_Killing ck = Utils.getCachedCKilling(p);
            if (ck == null)
                yield break;

            string curPID = ck.KFM_PID;
            for (int i = 0; i < Utils.PACKS.Length; i++)
            {
                string PID = Utils.PACKS[i];
                if (curPID == PID)
                    continue;

                yield return new Widgets.DropdownMenuElement<string>
                {
                    option = new FloatMenuOption(("KFM_" + PID + "ColorLib").Translate(), delegate
                    {
                        Comp_Killing ck2 = Utils.getCachedCKilling(p);
                        if (ck2 == null)
                            return;

                        if (ck2.KFM_isKing)
                        {
                            Messages.Message("KFM_cannotChangeKingPack".Translate(p.LabelCap), MessageTypeDefOf.NeutralEvent);
                            return;
                        }

                        if (ck2.KFM_isWarrior)
                        {
                            Find.WindowStack.Add(new Dialog_Msg("KFM_ConfirmWarriorChangePackTitle".Translate(), "KFM_ConfirmWarriorChangePackDetail".Translate(p.LabelCap), delegate
                            {
                                Utils.GCKFM.unsetPackWarrior(p);
                                changePack(p, PID);
                            }, false));
                        }
                        else
                        {
                            changePack(p, PID);
                        }
                    }, MenuOptionPriority.Default, null, null, 0f, null, null)
                };
            }
        }

        private static void changePack(Pawn p, string PID)
        {
            Comp_Killing ck = Utils.getCachedCKilling(p);
            if (ck == null)
                return;

            Utils.GCKFM.cancelCurrentPackMemberJob(p);
            Utils.GCKFM.cancelCurrentPackMemberGroupJob(p);

            Utils.GCKFM.removePackMember(ck.KFM_PID, p);
            Utils.GCKFM.addPackMember(PID, p);
            ck.KFM_PID = PID;
        }
    }
}
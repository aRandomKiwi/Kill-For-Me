using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;

namespace aRandomKiwi.KFM
{
    public class Alert_NoRallyZone : Alert
    {
        private readonly List<GlobalTargetInfo> culprits = new List<GlobalTargetInfo>();
        private static readonly Color alertColor = new Color(0.95294f, 0.611764f, 0.070588f, 1.0f);

        public Alert_NoRallyZone()
        {
            this.defaultPriority = AlertPriority.Critical;
        }

        public override string GetLabel()
        {
            return "KFM_AlertNoRallyZoneTitle".Translate();
        }

        public override TaggedString GetExplanation()
        {
            return "KFM_AlertNoRallyZoneDesc".Translate();
        }

        protected override Color BGColor
        {
            get
            {
                float num = Pulser.PulseBrightness(0.5f, Pulser.PulseBrightness(0.5f, 0.6f));
                return new Color(num, num, num) * alertColor;
            }
        }

        public override AlertReport GetReport()
        {
            if (Settings.hideRallyPointWarning || Utils.GCKFM == null)
                return false;

            culprits.Clear();
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                /*if (!map.IsPlayerHome)
                    continue;*/

                if (!Utils.GCKFM.hasRallyPoint(map.uniqueID))
                {
                    culprits.Add(new GlobalTargetInfo(map.Center, map));
                }
            }

            if (culprits.Count > 0)
                return AlertReport.CulpritsAre(culprits);

            return false;
        }
    }
}
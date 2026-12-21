using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace aRandomKiwi.KFM
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        static HarmonyPatches()
        {
            Harmony inst = new Harmony("rimworld.randomKiwi.KFM");
            Assembly assembly = Assembly.GetExecutingAssembly();

            foreach (Type type in assembly.GetTypes())
            {
                // On ne traite que les classes décorées avec [HarmonyPatch]
                if (type.GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0)
                {
                    try
                    {
                        inst.CreateClassProcessor(type).Patch();
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"[Kill For Me] Harmony patch failed {type.FullName} : {ex}");
                    }
                }
            }

            try
            {
                Utils.setAllowAllToKillState();
            }
            catch (Exception ex)
            {
                Log.Error($"[Kill For Me] Error on setAllowAllToKillState init : {ex}");
            }
        }

        public static FieldInfo MapFieldInfo;
    }
}
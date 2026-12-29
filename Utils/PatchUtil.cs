using System;
using AssetEditorTools.Patches;
using HarmonyLib;

namespace AssetEditorTools.Utils
{
    public static class PatchUtil
    {
        private const string HarmonyId = "t1a2l.AssetEditorTools";

        private static bool patched = false;

        public static void PatchAll()
        {
            if (patched) return;

            patched = true;

            var harmony = new Harmony(HarmonyId);
            Patch(harmony, typeof(BuildingInfoBasePatch));
            Patch(harmony, typeof(SaveRoutinePatch));
            Patch(harmony, typeof(AutoSavePatch));
            Patch(harmony, typeof(LoadAssetPanelPatch));
            Patch(harmony, typeof(BuildingAIPatch));
        }

        public static void UnpatchAll()
        {
            if (!patched) return;

            new Harmony(HarmonyId).UnpatchAll(HarmonyId);

            patched = false;
        }

        // One by one, so a failed patch doesn't stop the others or the mod
        private static void Patch(Harmony harmony, Type type)
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception ex)
            {
                LogHelper.Error("Patching {0} failed: {1}", type.Name, ex);
            }
        }
    }
}

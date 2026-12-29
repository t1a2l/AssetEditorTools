using System;
using AssetEditorTools.Utils;
using HarmonyLib;
using UnityEngine;

namespace AssetEditorTools.Patches
{
    /// <summary>
    /// The game adds foundation walls when a building is loaded in the asset editor and when a sub-building is saved,
    /// without removing the ones from last time. Remove those first, so the model no longer grows.
    /// </summary>
    [HarmonyPatch(typeof(BuildingInfoBase), "CalculateGeneratedInfo", [typeof(MeshFilter[]), typeof(SkinnedMeshRenderer[])])]
    public static class BuildingInfoBasePatch
    {
        [HarmonyPrefix]
        public static void Prefix(BuildingInfoBase __instance, MeshFilter[] filters)
        {
            try
            {
                if (BuildingMeshUtil.IsAssetEditor())
                {
                    BuildingMeshUtil.RemoveOldWalls(__instance, filters);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error("Removing the old foundation walls failed: {0}", ex);
            }
        }
    }
}

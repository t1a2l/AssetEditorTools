using System;
using AssetEditorTools.Utils;
using HarmonyLib;

namespace AssetEditorTools.Patches
{
    /// <summary>
    /// The game doesn't prepare the LOD of sub-buildings that are first loaded from the load asset panel,
    /// so they disappear when zoomed out until the game is restarted.
    /// </summary>
    [HarmonyPatch(typeof(LoadAssetPanel), "OnLoad")]
    public static class LoadAssetPanelPatch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            try
            {
                if (BuildingMeshUtil.IsAssetEditor() && LoadingManager.instance.m_loadingComplete)
                {
                    SubBuildingLodUtil.PrepareNewBuildings();
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error("Preparing the LOD of the sub-buildings failed: {0}", ex);
            }
        }
    }
}

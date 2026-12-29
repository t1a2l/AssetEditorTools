using AssetEditorTools.Utils;
using HarmonyLib;

namespace AssetEditorTools.Patches
{
    /// <summary>
    /// From 1000 m the game draws buildings as one combined mesh with the shared LOD textures, which sub-buildings loaded
    /// after the level aren't part of. In the asset editor keep drawing each building with its own LOD instead.
    /// </summary>
    [HarmonyPatch(typeof(BuildingAI), "PopulateGroupData")]
    public static class BuildingAIPatch
    {
        // The game's own limit for drawing the combined mesh
        private const float MaxDistance = 20000f;

        [HarmonyPostfix]
        public static void Postfix(BuildingAI __instance, int layer, ref float maxInstanceDistance)
        {
            // Only the layer of the buildings, not their props and lights
            if (__instance.m_info.m_prefabDataLayer == layer && maxInstanceDistance < MaxDistance && BuildingMeshUtil.IsAssetEditor())
            {
                maxInstanceDistance = MaxDistance;
            }
        }
    }
}

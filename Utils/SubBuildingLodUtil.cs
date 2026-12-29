using System;
using UnityEngine;

namespace AssetEditorTools.Utils
{
    public static class SubBuildingLodUtil
    {
        /// <summary>
        /// Prepares the LOD of buildings that were added after the level was loaded.
        /// The game's own BuildingManager.InitRenderData can't be used for this: it packs the LOD textures of only the new
        /// buildings over the shared atlas, which breaks the LOD of all the others. So each one uses its own LOD textures,
        /// and BuildingAIPatch keeps the far combined mesh, which always uses the atlas, from being drawn.
        /// </summary>
        public static void PrepareNewBuildings()
        {
            var count = PrefabCollection<BuildingInfo>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                var info = PrefabCollection<BuildingInfo>.GetLoaded(i);
                if (info == null || info.m_hasLodData)
                {
                    continue;
                }

                Prepare(info);

                if (info.m_subMeshes == null)
                {
                    continue;
                }
                foreach (var subMesh in info.m_subMeshes)
                {
                    var subInfo = subMesh?.m_subInfo;
                    if (subInfo != null && !subInfo.m_hasLodData)
                    {
                        Prepare(subInfo);
                    }
                }
            }
        }

        private static void Prepare(BuildingInfoBase info)
        {
            // Set first like the game does, so a broken LOD isn't tried again on every load
            info.m_hasLodData = true;

            if (info.m_lodMesh == null || info.m_lodMaterial == null)
            {
                return;
            }

            try
            {
                var manager = BuildingManager.instance;
                info.InitMeshData(new Rect(0f, 0f, 1f, 1f),
                    GetTexture(info.m_lodMaterial, manager.ID_MainTex),
                    GetTexture(info.m_lodMaterial, manager.ID_XYSMap),
                    GetTexture(info.m_lodMaterial, manager.ID_ACIMap));
                LogHelper.Information("Prepared the LOD of {0}", info.name);
            }
            catch (Exception ex)
            {
                LogHelper.Error("Preparing the LOD of {0} failed: {1}", info.name, ex);
            }
        }

        private static Texture2D GetTexture(Material material, int id)
        {
            return material.HasProperty(id) ? material.GetTexture(id) as Texture2D : null;
        }
    }
}

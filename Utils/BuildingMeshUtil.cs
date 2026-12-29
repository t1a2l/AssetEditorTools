using System;
using System.Collections.Generic;
using UnityEngine;

namespace AssetEditorTools.Utils
{
    public static class BuildingMeshUtil
    {
        // Buildings whose model was too big for the game to add walls to, so it is empty now
        private static readonly HashSet<int> brokenBuildings = new();

        public static bool IsAssetEditor()
        {
            return ToolManager.exists && ToolManager.instance.m_properties != null
                && (ToolManager.instance.m_properties.m_mode & ItemClass.Availability.AssetEditor) != 0;
        }

        /// <summary>
        /// The mesh the game adds the walls to: the first one that is set.
        /// </summary>
        public static MeshFilter GetMainFilter(MeshFilter[] filters)
        {
            foreach (var filter in filters)
            {
                if (filter != null && filter.sharedMesh != null)
                {
                    return filter;
                }
            }
            return null;
        }

        /// <summary>
        /// Gives the building its own copy of the mesh without the walls from earlier saves.
        /// </summary>
        public static void RemoveOldWalls(BuildingInfoBase info, MeshFilter[] filters)
        {
            var filter = GetMainFilter(filters);
            if (filter == null || !filter.sharedMesh.isReadable)
            {
                return;
            }

            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            var triangles = mesh.triangles;

            if (FoundationWalls.CountVerticesAfterSave(vertices, uv, triangles) > FoundationWalls.MaxVertices)
            {
                brokenBuildings.Add(info.GetInstanceID());
                LogHelper.Error("The model of {0} is too big, the game can't add its foundation walls", info.name);
            }

            int walls = FoundationWalls.CountWalls(vertices, uv, triangles);
            if (walls == 0)
            {
                return;
            }

            int vertexCount = vertices.Length - walls * 4;
            var normals = Cut(mesh.normals, vertexCount);
            var tangents = Cut(mesh.tangents, vertexCount);
            var colors = Cut(mesh.colors32, vertexCount);

            // The mesh can be shared with the loaded asset, so only change a copy
            var copy = UnityEngine.Object.Instantiate(mesh);
            copy.name = mesh.name;
            copy.Clear(false);
            copy.vertices = Cut(vertices, vertexCount);
            copy.normals = normals;
            copy.tangents = tangents;
            copy.colors32 = colors;
            copy.uv = Cut(uv, vertexCount);
            copy.triangles = Cut(triangles, triangles.Length - walls * 6);

            filter.sharedMesh = copy;
            if (info.m_mesh == mesh)
            {
                info.m_mesh = copy;
            }

            LogHelper.Information("Removed {0} old foundation walls from {1}, vertices {2} -> {3}", walls, info.name, vertices.Length, vertexCount);
        }

        /// <summary>
        /// Lists the parts that the game would save without a model.
        /// </summary>
        public static void CheckBuilding(BuildingInfo building, List<string> tooBig, List<string> empty)
        {
            if (brokenBuildings.Contains(building.GetInstanceID()))
            {
                tooBig.Add(building.name);
            }

            if (building.m_subBuildings == null)
            {
                return;
            }

            var done = new HashSet<BuildingInfo>();
            foreach (var subBuilding in building.m_subBuildings)
            {
                var info = subBuilding?.m_buildingInfo;
                if (info == null || !done.Add(info))
                {
                    continue;
                }

                var filter = GetMainFilter(info.GetComponentsInChildren<MeshFilter>(true));
                if (filter == null)
                {
                    // Parts without any model are fine
                    continue;
                }

                var mesh = filter.sharedMesh;
                if (brokenBuildings.Contains(info.GetInstanceID()))
                {
                    tooBig.Add(info.name);
                }
                else if (!mesh.isReadable || mesh.vertexCount == 0)
                {
                    empty.Add(info.name);
                }
                else if (FoundationWalls.CountVerticesAfterSave(mesh.vertices, mesh.uv, mesh.triangles) > FoundationWalls.MaxVertices)
                {
                    tooBig.Add(info.name);
                }
            }
        }

        private static T[] Cut<T>(T[] array, int length)
        {
            if (array.Length <= length)
            {
                return array;
            }
            var result = new T[length];
            Array.Copy(array, result, length);
            return result;
        }
    }
}

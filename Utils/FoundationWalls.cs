using UnityEngine;

namespace AssetEditorTools.Utils
{
    /// <summary>
    /// Finds the foundation walls that BuildingInfoBase.CalculateGeneratedInfo adds to a building model.
    /// The game adds one wall (4 vertices, 2 triangles) at the end of the mesh for every triangle edge at ground level,
    /// but it also counts the top edges of the walls that are already there, so they double each time it runs.
    /// Only works on arrays, so it can be tested without the game.
    /// </summary>
    public static class FoundationWalls
    {
        // Unity refuses a mesh with more vertices than this and leaves it empty
        public const int MaxVertices = 65000;

        private const float Tolerance = 0.001f;

        /// <summary>
        /// Counts the walls at the end of the mesh. Every layer must match exactly what the game would have made
        /// from the triangles before it, so the author's own geometry below ground is never counted.
        /// </summary>
        public static int CountWalls(Vector3[] vertices, Vector2[] uv, int[] triangles)
        {
            if (uv.Length != vertices.Length)
            {
                return 0;
            }

            int edges = CountGroundEdges(vertices, triangles);
            int walls = 0;

            // Each wall has one ground edge itself, so the newest layer is always half of all the ground edges
            while (edges > 0 && edges % 2 == 0)
            {
                int layer = edges / 2;
                if (!IsWallLayer(vertices, uv, triangles, vertices.Length - walls * 4, triangles.Length - walls * 6, layer))
                {
                    break;
                }
                walls += layer;
                edges = layer;
            }

            return walls;
        }

        /// <summary>
        /// The number of walls the game would add to this mesh.
        /// </summary>
        public static int CountGroundEdges(Vector3[] vertices, int[] triangles)
        {
            int count = 0;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (GetGroundEdge(vertices, triangles, i, out _, out _))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// The number of vertices after the old walls are removed and the game has added one new layer.
        /// </summary>
        public static int CountVerticesAfterSave(Vector3[] vertices, Vector2[] uv, int[] triangles)
        {
            int walls = CountWalls(vertices, uv, triangles);
            int edges = CountGroundEdges(vertices, triangles) - walls;
            return vertices.Length - walls * 4 + edges * 4;
        }

        // Same rule as the game: exactly two corners of the triangle at ground level
        private static bool GetGroundEdge(Vector3[] vertices, int[] triangles, int index, out Vector3 from, out Vector3 to)
        {
            Vector3 a = vertices[triangles[index]];
            Vector3 b = vertices[triangles[index + 1]];
            Vector3 c = vertices[triangles[index + 2]];
            bool groundA = IsGround(a);
            bool groundB = IsGround(b);
            bool groundC = IsGround(c);

            from = a;
            to = b;
            if (groundA && groundB)
            {
                return !groundC;
            }
            if (groundB && groundC)
            {
                from = b;
                to = c;
                return true;
            }
            if (groundC && groundA)
            {
                from = c;
                to = a;
                return true;
            }
            return false;
        }

        private static bool IsGround(Vector3 vertex)
        {
            return vertex.y > -0.04f && vertex.y < 0.04f;
        }

        // Checks that the last walls before the given ends are the walls the game makes from the triangles before them
        private static bool IsWallLayer(Vector3[] vertices, Vector2[] uv, int[] triangles, int vertexEnd, int triangleEnd, int layer)
        {
            int vertex = vertexEnd - layer * 4;
            int triangleStart = triangleEnd - layer * 6;
            if (vertex <= 0 || triangleStart <= 0)
            {
                return false;
            }

            int triangle = triangleStart;
            for (int i = 0; i < triangleStart; i += 3)
            {
                if (triangles[i] >= vertexEnd - layer * 4 || triangles[i + 1] >= vertexEnd - layer * 4 || triangles[i + 2] >= vertexEnd - layer * 4)
                {
                    return false;
                }
                if (!GetGroundEdge(vertices, triangles, i, out Vector3 from, out Vector3 to))
                {
                    continue;
                }
                if (triangle >= triangleEnd || !IsWall(vertices, uv, triangles, vertex, triangle, from, to))
                {
                    return false;
                }
                vertex += 4;
                triangle += 6;
            }

            return triangle == triangleEnd;
        }

        private static bool IsWall(Vector3[] vertices, Vector2[] uv, int[] triangles, int vertex, int triangle, Vector3 from, Vector3 to)
        {
            return triangles[triangle] == vertex + 2 && triangles[triangle + 1] == vertex + 1 && triangles[triangle + 2] == vertex
                && triangles[triangle + 3] == vertex + 3 && triangles[triangle + 4] == vertex + 1 && triangles[triangle + 5] == vertex + 2
                && IsAt(vertices[vertex], from, -1f) && IsAt(vertices[vertex + 1], from, 0f)
                && IsAt(vertices[vertex + 2], to, -1f) && IsAt(vertices[vertex + 3], to, 0f)
                && IsClose(uv[vertex].y, -0.125f) && IsClose(uv[vertex + 1].y, 0f)
                && IsClose(uv[vertex + 2].y, -0.125f) && IsClose(uv[vertex + 3].y, 0f);
        }

        private static bool IsAt(Vector3 vertex, Vector3 position, float height)
        {
            return IsClose(vertex.x, position.x) && IsClose(vertex.y, height) && IsClose(vertex.z, position.z);
        }

        private static bool IsClose(float a, float b)
        {
            float difference = a - b;
            return difference < Tolerance && difference > -Tolerance;
        }
    }
}

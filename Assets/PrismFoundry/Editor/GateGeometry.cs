using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PrismFoundry.Editor
{
    // Each outline generates a solid key and the complementary part of a floating disc.
    internal sealed class GateGeometry
    {
        private const float Pitch = .385f;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly bool[,] occupied = new bool[7, 7];
        private readonly bool isGate;

        public static FoundryShape[] CreateSet()
        {
            return new[]
            {
                Pair("Fork", ".###.", "..#..", "..#..", "..#..", "....."),
                Pair("Kite", "..#..", ".###.", "#####", "..#..", "..#.."),
                Pair("Step", ".....", ".###.", ".#...", ".##..", "....."),
                Pair("Bolt", ".....", "###..", "..#..", "..###", "....."),
                Pair("Hook", ".#...", ".#...", ".###.", "...#.", "....."),
                Pair("Anchor", "..#..", "..#..", "#.#.#", "#####", "....."),
                Pair("Arrow", ".....", "...#.", "#####", "...#.", "....."),
                Pair("Wave", ".#...", ".###.", "...#.", "..##.", "....."),
                Pair("Bridge", ".....", ".###.", ".#.#.", ".#.#.", "....."),
                Pair("Pennant", ".###.", ".##..", ".#...", ".#...", ".#...")
            };
        }

        private static FoundryShape Pair(string name, params string[] rows)
        {
            bool halfTurn = true;
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                    halfTurn &= rows[y][x] == rows[4 - y][4 - x];

            return new FoundryShape
            {
                name = name,
                symmetryPeriod = halfTurn ? 2 : 4,
                piece = new GateGeometry(false, rows).Save(name + " Key"),
                gate = new GateGeometry(true, rows).Save(name + " Gate")
            };
        }

        private GateGeometry(bool gate, string[] rows)
        {
            isGate = gate;
            for (int x = 0; x < 7; x++)
                for (int z = 0; z < 7; z++)
                {
                    bool filled = x > 0 && x < 6 && z > 0 && z < 6 && rows[5 - z][x - 1] == '#';
                    occupied[x, z] = filled != gate;
                }

            for (int x = 0; x < 7; x++)
                for (int z = 0; z < 7; z++)
                    if (Filled(x, z))
                        Tile(x, z);
        }

        private bool Filled(int x, int z) => x >= 0 && x < 7 && z >= 0 && z < 7 && occupied[x, z];

        private Vector3 Vertex(int x, int z, float inset, float height)
        {
            Vector3 radial = new Vector3(x - 3.5f, 0f, z - 3.5f);
            if (x == 0 || x == 7 || z == 0 || z == 7)
                return radial.normalized * (1.59f - inset) + Vector3.up * height;

            int left = (Filled(x - 1, z) ? 1 : 0) + (Filled(x - 1, z - 1) ? 1 : 0);
            int right = (Filled(x, z) ? 1 : 0) + (Filled(x, z - 1) ? 1 : 0);
            int near = (Filled(x, z - 1) ? 1 : 0) + (Filled(x - 1, z - 1) ? 1 : 0);
            int far = (Filled(x, z) ? 1 : 0) + (Filled(x - 1, z) ? 1 : 0);
            Vector3 inward = new Vector3(System.Math.Sign(right - left), 0f, System.Math.Sign(far - near));
            return radial * Pitch + inward * (inset + .012f) + Vector3.up * height;
        }

        private void Tile(int x, int z)
        {
            const float bevel = .022f;
            float bottom = isGate ? -.155f : -.275f;
            Vector3 a = Vertex(x, z, bevel, 0f);
            Vector3 b = Vertex(x, z + 1, bevel, 0f);
            Vector3 c = Vertex(x + 1, z + 1, bevel, 0f);
            Vector3 d = Vertex(x + 1, z, bevel, 0f);
            Quad(a, b, c, d);
            Quad(Vertex(x, z, 0, bottom), Vertex(x + 1, z, 0, bottom),
                 Vertex(x + 1, z + 1, 0, bottom), Vertex(x, z + 1, 0, bottom));

            void Edge(Vector3 start, Vector3 end, int x1, int z1, int x2, int z2)
            {
                Vector3 lipA = Vertex(x1, z1, 0f, -bevel);
                Vector3 lipB = Vertex(x2, z2, 0f, -bevel);
                Quad(start, lipA, lipB, end);
                Quad(lipA, Vertex(x1, z1, 0f, bottom), Vertex(x2, z2, 0f, bottom), lipB);
            }

            if (!Filled(x - 1, z)) Edge(a, b, x, z, x, z + 1);
            if (!Filled(x, z + 1)) Edge(b, c, x, z + 1, x + 1, z + 1);
            if (!Filled(x + 1, z)) Edge(c, d, x + 1, z + 1, x + 1, z);
            if (!Filled(x, z - 1)) Edge(d, a, x + 1, z, x, z);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = points.Count;
            points.AddRange(new[] { a, b, c, d });
            indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        private Mesh Save(string name)
        {
            string path = $"{FoundryArt.Generated}/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            if (!AssetDatabase.Contains(mesh)) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}

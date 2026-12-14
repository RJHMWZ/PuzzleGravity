using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PrismFoundry.Editor
{
    // The same occupancy mask defines both halves of each fit.
    internal sealed class GateGeometry
    {
        private const float Pitch = .385f;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int> indices = new List<int>();
        private readonly bool[,] occupied = new bool[7, 7];
        private readonly bool isGate;
        // The pivot and fracture coordinates are shared by every face of one closed shard.
        private readonly List<Vector4> pivots = new List<Vector4>();
        private readonly List<Vector4> edges = new List<Vector4>();
        private int shardIndex;

        public static FoundryShape[] CreateSet()
        {
            return new[]
            {
                Pair("Fork", ".###.", "..#..", "..#..", "..#..", "....."),
                Pair("Cross", ".....", "..#..", ".###.", "..#..", "....."),
                Pair("Twins", ".....", ".###.", ".....", ".###.", "....."),
                Pair("Four Corners", ".....", ".#.#.", ".....", ".#.#.", "....."),
                Pair("Kite", "..#..", ".###.", "#####", "..#..", "..#.."),
                Pair("Step", ".....", ".###.", ".#...", ".##..", "....."),
                Pair("Bolt", ".....", "###..", "..#..", "..###", "....."),
                Pair("Hook", ".#...", ".#...", ".###.", "...#.", "....."),
                Pair("Anchor", "..#..", "..#..", "#.#.#", "#####", "....."),
                Pair("Arrow", ".....", "...#.", "#####", "...#.", "....."),
                Pair("Wave", ".#...", ".###.", "...#.", "..##.", "....."),
                Pair("Bridge", ".....", ".###.", ".#.#.", ".#.#.", "....."),
                Pair("Pennant", ".###.", ".##..", ".#...", ".#...", ".#..."),
                Polar("Starlight", 5, 10, a => .69f + .315f * Mathf.Cos(5*a), 10),
                Polar("Clover", 3, 42, a => .72f + .225f * Mathf.Cos(3*a), 0),
                Polar("Turbine", 4, 40, a => .69f + .222f * Mathf.Cos(4*a) + .125f * Mathf.Sin(8*a), 8),
                Polar("Comet", 1, 36, a => .59f + .38f * Mathf.Pow(.5f + .5f*Mathf.Cos(a), 6) + .12f*Mathf.Sin(a), 6),
                Polar("Dahlia", 6, 48, a => .74f + .214f * Mathf.Cos(6*a), 12),
                Polar("Gem", 2, 8, a => .74f + .218f * Mathf.Cos(2*a) + .105f * Mathf.Cos(4*a), 8),
                Polar("Saw", 5, 30, a => .74f + .16f * Mathf.Cos(5*a) + .11f * Mathf.Sin(10*a), 0),
                Polar("Butterfly", 2, 40, a => .64f - .275f * Mathf.Cos(2*a) - .155f * Mathf.Cos(4*a), 8),
                Polar("Delta", 3, 12, a => .75f + .246f * Mathf.Cos(3*a), 6)
            };
        }

        private static FoundryShape Pair(string name, params string[] rows)
        {
            bool halfTurn = true, quarterTurn = true;
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                {
                    halfTurn &= rows[y][x] == rows[4 - y][4 - x];
                    quarterTurn &= rows[y][x] == rows[x][4 - y];
                }

            return new FoundryShape
            {
                name = name,
                symmetryPeriod = quarterTurn ? 1 : halfTurn ? 2 : 4,
                piece = new GateGeometry(false, rows).Save(name + " Key"),
                gate = new GateGeometry(true, rows).Save(name + " Gate")
            };
        }

        private static FoundryShape Polar(string name, int order, int segments, System.Func<float,float> radius, int sides)
        {
            var piece = new GateGeometry(false);
            var plate = new GateGeometry(true);
            Vector3 Point(int i, float band)
            {
                float a = (i % segments) * (Mathf.PI * 2f / segments);
                float outer = 1.43f;
                if (sides > 0)
                {
                    float half = Mathf.PI / sides;
                    outer = 1.365f / Mathf.Cos(Mathf.Repeat(a, 2*half)-half);
                }
                float r = radius(a);
                float distance = band < 0 ? r - .018f : Mathf.Lerp(r + .023f,outer,band);
                return new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)) * distance;
            }

            for (int i = 0; i < segments; i++)
            {
                var a = Point(i,-1);
                var b = Point(i+1,-1);
                piece.Prism(Vector3.zero, a, b, false, true, false);
                int rings = segments <= 16 ? 2 : 1;
                for (int k=0; k<rings; k++)
                {
                    float low = (float)k/rings, high = (float)(k+1)/rings;
                    plate.Patch(Point(i,low),Point(i,high),Point(i+1,high),Point(i+1,low),
                        false,k==rings-1,false,k==0,i%2==1);
                }
            }
            return new FoundryShape { name=name, radialOrder=order, piece=piece.Save(name+" Key"), gate=plate.Save(name+" Gate") };
        }

        private GateGeometry(bool gate) => isGate = gate;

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

        private Vector3 Vertex(int x, int z)
        {
            Vector3 radial = new Vector3(x - 3.5f, 0f, z - 3.5f);
            int left = (Filled(x - 1, z) ? 1 : 0) + (Filled(x - 1, z - 1) ? 1 : 0);
            int right = (Filled(x, z) ? 1 : 0) + (Filled(x, z - 1) ? 1 : 0);
            int near = (Filled(x, z - 1) ? 1 : 0) + (Filled(x - 1, z - 1) ? 1 : 0);
            int far = (Filled(x, z) ? 1 : 0) + (Filled(x - 1, z) ? 1 : 0);
            Vector3 inward = new Vector3(System.Math.Sign(right - left), 0f, System.Math.Sign(far - near));
            return radial * Pitch + inward * .012f;
        }

        private void Tile(int x, int z)
        {
            Vector3 a = Vertex(x,z), b = Vertex(x,z+1);
            Vector3 c = Vertex(x+1,z+1), d = Vertex(x+1,z);
            Patch(a,b,c,d,!Filled(x-1,z),!Filled(x,z+1),!Filled(x+1,z),!Filled(x,z-1),(x+z)%2==0);
        }

        private void Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool ab,bool bc,bool cd,bool da,bool flip)
        {
            if (flip)
            {
                Prism(a,b,d,ab,false,da);
                Prism(b,c,d,bc,cd,false);
            }
            else
            {
                Prism(a,b,c,ab,bc,false);
                Prism(c,d,a,cd,da,false);
            }
        }

        private void Prism(Vector3 a,Vector3 b,Vector3 c,bool ab,bool bc,bool ca)
        {
            float area = Vector3.Cross(b-a,c-a).y;
            if (area < .00001f) throw new System.InvalidOperationException("Invalid gate triangle");
            Vector3 center = (a+b+c)/3f;
            float seed = Mathf.Repeat(++shardIndex * .618034f,1f);
            Vector3 down = Vector3.down * (isGate ? .155f : .275f);
            int mask = (bc ? 1:0) + (ca ? 2:0) + (ab ? 4:0);
            void VertexData(Vector3 v, float side, float x=0, float y=0, float z=0)
            {
                points.Add(v);
                pivots.Add(new Vector4(center.x,center.z,seed,side));
                edges.Add(new Vector4(x,y,z,mask));
            }
            // Six shared corners instead of eighteen separate face vertices.
            // Coated derives a flat normal from the deformed face in screen space.
            void Wall(int from, int to)
            {
                indices.Add(from);
                indices.Add(from+3);
                indices.Add(to+3);
                indices.Add(from);
                indices.Add(to+3);
                indices.Add(to);
            }
            int n = points.Count;
            VertexData(a,0,area/(b-c).magnitude);
            VertexData(b,0,0,area/(c-a).magnitude);
            VertexData(c,0,0,0,area/(a-b).magnitude);
            VertexData(a+down,-1);
            VertexData(b+down,-1);
            VertexData(c+down,-1);
            indices.AddRange(new[]{n,n+1,n+2,n+3,n+5,n+4});
            Wall(n,n+1);
            Wall(n+1,n+2);
            Wall(n+2,n);
        }

        private Mesh Save(string name)
        {
            string path = $"{FoundryArt.Generated}/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) mesh = new Mesh { name = name };
            mesh.Clear(false);
            mesh.SetVertices(points);
            mesh.SetUVs(0,pivots);
            mesh.SetUVs(1,edges);
            mesh.SetTriangles(indices, 0);
            if (!AssetDatabase.Contains(mesh)) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}

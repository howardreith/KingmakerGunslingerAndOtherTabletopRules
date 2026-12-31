using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// Turns centre lines into one owned mesh: a tube per limb, its pale sucker side turned into the curl. Arrays are
    /// allocated once and rewritten in place, so a moving field costs no garbage.
    /// </summary>
    internal sealed class TentacleMeshBuilder
    {
        internal const int Sides = 9; // the last column repeats the first, for the texture seam
        private const int PerLimb = TentaclePose.Rings * Sides;
        private static readonly float[] SideCos = new float[Sides], SideSin = new float[Sides];
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        private readonly bool[] _drawn; // a new mesh starts with every limb collapsed
        internal readonly Mesh Mesh;

        static TentacleMeshBuilder()
        {
            for (int side = 0; side < Sides; side++)
            {
                SideCos[side] = Mathf.Cos(Mathf.PI * 2f * side / (Sides - 1));
                SideSin[side] = Mathf.Sin(Mathf.PI * 2f * side / (Sides - 1));
            }
        }

        internal TentacleMeshBuilder(string name, int limbs)
        {
            _vertices = new Vector3[limbs * PerLimb];
            _normals = new Vector3[limbs * PerLimb];
            _drawn = new bool[limbs];
            var uv = new Vector2[limbs * PerLimb];
            var triangles = new int[limbs * (TentaclePose.Rings - 1) * (Sides - 1) * 6];
            int at = 0;
            for (int limb = 0; limb < limbs; limb++)
                for (int ring = 0; ring < TentaclePose.Rings; ring++)
                    for (int side = 0; side < Sides; side++)
                    {
                        int vertex = limb * PerLimb + ring * Sides + side;
                        uv[vertex] = new Vector2(side / (float)(Sides - 1), ring / (float)(TentaclePose.Rings - 1));
                        if (ring == TentaclePose.Rings - 1 || side == Sides - 1) continue;
                        triangles[at++] = vertex; triangles[at++] = vertex + Sides; triangles[at++] = vertex + 1;
                        triangles[at++] = vertex + 1; triangles[at++] = vertex + Sides; triangles[at++] = vertex + Sides + 1;
                    }
            Mesh = new Mesh { name = name };
            if (_vertices.Length > 65535) Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            Mesh.MarkDynamic();
            Mesh.vertices = _vertices;
            Mesh.normals = _normals;
            Mesh.uv = uv;
            Mesh.triangles = triangles;
        }

        /// <summary>Collapses an unused limb to a point.</summary>
        internal void Hide(int limb)
        {
            if (!_drawn[limb]) return;
            _drawn[limb] = false;
            System.Array.Clear(_vertices, limb * PerLimb, PerLimb);
        }

        /// <summary>Writes one limb. <paramref name="inward"/> is the plan direction its curl turns towards.</summary>
        internal void Write(int limb, Vector3 origin, TentaclePoint[] line, float radius, Vector3 inward)
        {
            _drawn[limb] = true;
            // Plain numbers instead of vector calls: this runs for thousands of vertices in every frame.
            float tx = 0, ty = 1, tz = 0, ax = inward.x, ay = inward.y, az = inward.z;
            int vertex = limb * PerLimb;
            for (int ring = 0; ring < TentaclePose.Rings; ring++)
            {
                TentaclePoint before = line[ring == 0 ? 0 : ring - 1], after = line[ring == TentaclePose.Rings - 1 ? ring : ring + 1];
                float x = after.X - before.X, y = after.Y - before.Y, z = after.Z - before.Z, square = x * x + y * y + z * z;
                if (square > 1e-10f)
                {
                    float unit = 1f / (float)System.Math.Sqrt(square);
                    x *= unit; y *= unit; z *= unit;
                    // Carry the frame along the bend without twist: the smallest rotation from the last direction to this one.
                    float cos = tx * x + ty * y + tz * z;
                    if (cos > -0.999f)
                    {
                        float sx = tx + x, sy = ty + y, sz = tz + z, along = (ax * sx + ay * sy + az * sz) / (1f + cos), old = ax * tx + ay * ty + az * tz;
                        ax += 2f * old * x - along * sx;
                        ay += 2f * old * y - along * sy;
                        az += 2f * old * z - along * sz;
                    }
                    tx = x; ty = y; tz = z;
                }
                float into = ax * tx + ay * ty + az * tz;
                ax -= into * tx; ay -= into * ty; az -= into * tz;
                float size = ax * ax + ay * ay + az * az;
                if (size < 1e-8f) { ax = 0; ay = tz; az = -ty; size = ay * ay + az * az; } // across the limb, whatever way it points
                size = 1f / (float)System.Math.Sqrt(size);
                ax *= size; ay *= size; az *= size;
                float bx = ty * az - tz * ay, by = tz * ax - tx * az, bz = tx * ay - ty * ax;
                float cx = origin.x + line[ring].X, cy = origin.y + line[ring].Y, cz = origin.z + line[ring].Z, thickness = radius * TentaclePose.RingThickness[ring];
                for (int side = 0; side < Sides; side++, vertex++)
                {
                    // Column 0 is the back of the curl; the middle column is the sucker side.
                    float c = SideCos[side], s = SideSin[side], ox = bx * s - ax * c, oy = by * s - ay * c, oz = bz * s - az * c;
                    _normals[vertex].x = ox; _normals[vertex].y = oy; _normals[vertex].z = oz;
                    _vertices[vertex].x = cx + ox * thickness; _vertices[vertex].y = cy + oy * thickness; _vertices[vertex].z = cz + oz * thickness;
                }
            }
        }

        internal void Apply(Bounds bounds)
        {
            Mesh.vertices = _vertices;
            Mesh.normals = _normals;
            Mesh.bounds = bounds;
        }
    }

    /// <summary>The original skin, painted once in code: charcoal with a blue-violet back and a row of pale suckers.</summary>
    internal static class TentacleSkin
    {
        private const int Width = 64, Height = 256;

        internal static Texture2D Paint(bool light)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, true) { name = light ? "KMG_BlackTentacles_Light" : "KMG_BlackTentacles_Skin",
                wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 4 };
            var pixels = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float u = x / (float)Width, v = y / (float)Height;
                    float back = 0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 2f);
                    float mottle = Mathf.PerlinNoise(x * 0.17f, y * 0.085f), fold = Mathf.PerlinNoise(3.1f, y * 0.21f);
                    // The lit edges sit between the back and the belly, where the curve turns away from the light.
                    float edge = Mathf.Exp(-Mathf.Pow((Mathf.Abs(u - 0.5f) - 0.27f) / 0.07f, 2f));
                    float belly = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) / 0.13f);
                    float cup = 0;
                    if (v > 0.12f && v < 0.92f)
                    {
                        float row = v * 15f, across = (u - 0.5f) / 0.085f, along = (row - Mathf.Floor(row) - 0.5f) / 0.36f;
                        float distance = Mathf.Sqrt(across * across + along * along);
                        cup = Mathf.Exp(-Mathf.Pow((distance - 0.78f) / 0.24f, 2f)) - 0.5f * Mathf.Clamp01(1f - distance / 0.5f);
                    }
                    if (light)
                    {
                        pixels[y * Width + x] = new Color(0.20f, 0.18f, 0.29f) * (edge * (0.55f + 0.45f * mottle) * (0.35f + 0.65f * v)) +
                            new Color(0.10f, 0.07f, 0.13f) * Mathf.Max(0, cup) * 0.5f;
                        continue;
                    }
                    Color skin = Color.Lerp(new Color(0.030f, 0.028f, 0.040f), new Color(0.085f, 0.080f, 0.120f), 0.65f * mottle + 0.35f * fold);
                    skin += new Color(0.10f, 0.097f, 0.145f) * edge * (0.5f + 0.5f * mottle);
                    skin += new Color(0.02f, 0.02f, 0.035f) * back;
                    skin = Color.Lerp(skin, new Color(0.16f, 0.12f, 0.17f), 0.6f * belly);
                    skin += new Color(0.20f, 0.15f, 0.19f) * cup * 0.8f;
                    pixels[y * Width + x] = skin;
                }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}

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
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        internal readonly Mesh Mesh;

        internal TentacleMeshBuilder(string name, int limbs)
        {
            _vertices = new Vector3[limbs * PerLimb];
            _normals = new Vector3[limbs * PerLimb];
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
            Mesh.MarkDynamic();
            Mesh.vertices = _vertices;
            Mesh.normals = _normals;
            Mesh.uv = uv;
            Mesh.triangles = triangles;
        }

        /// <summary>Collapses an unused limb to a point.</summary>
        internal void Hide(int limb)
        {
            System.Array.Clear(_vertices, limb * PerLimb, PerLimb);
        }

        /// <summary>Writes one limb. <paramref name="inward"/> is the plan direction its curl turns towards.</summary>
        internal void Write(int limb, Vector3 origin, TentaclePoint[] line, float radius, Vector3 inward)
        {
            Vector3 previous = Vector3.up, across = inward;
            for (int ring = 0; ring < TentaclePose.Rings; ring++)
            {
                TentaclePoint before = line[ring == 0 ? 0 : ring - 1], after = line[ring == TentaclePose.Rings - 1 ? ring : ring + 1];
                var tangent = new Vector3(after.X - before.X, after.Y - before.Y, after.Z - before.Z);
                tangent = tangent.sqrMagnitude < 1e-10f ? previous : tangent.normalized;
                // Carry the frame along the bend without twist.
                across = Quaternion.FromToRotation(previous, tangent) * across;
                across = Vector3.ProjectOnPlane(across, tangent);
                across = across.sqrMagnitude < 1e-8f ? Vector3.Cross(tangent, Vector3.right) : across;
                across.Normalize();
                Vector3 beside = Vector3.Cross(tangent, across);
                previous = tangent;
                var centre = origin + new Vector3(line[ring].X, line[ring].Y, line[ring].Z);
                float thickness = TentaclePose.Thickness(radius, ring / (float)(TentaclePose.Rings - 1));
                for (int side = 0; side < Sides; side++)
                {
                    float angle = Mathf.PI * 2f * side / (Sides - 1);
                    // Column 0 is the back of the curl; the middle column is the sucker side.
                    Vector3 outward = -across * Mathf.Cos(angle) + beside * Mathf.Sin(angle);
                    int vertex = limb * PerLimb + ring * Sides + side;
                    _vertices[vertex] = centre + outward * thickness;
                    _normals[vertex] = outward;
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
                        pixels[y * Width + x] = new Color(0.20f, 0.17f, 0.42f) * (edge * (0.55f + 0.45f * mottle) * (0.35f + 0.65f * v)) +
                            new Color(0.10f, 0.07f, 0.13f) * Mathf.Max(0, cup) * 0.5f;
                        continue;
                    }
                    Color skin = Color.Lerp(new Color(0.030f, 0.028f, 0.040f), new Color(0.085f, 0.080f, 0.120f), 0.65f * mottle + 0.35f * fold);
                    skin += new Color(0.10f, 0.095f, 0.20f) * edge * (0.5f + 0.5f * mottle);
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

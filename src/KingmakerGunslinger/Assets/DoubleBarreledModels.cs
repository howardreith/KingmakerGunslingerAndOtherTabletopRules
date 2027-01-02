using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// The project's own models of the two double-barreled firearms. Each is a mesh and a painting from the mod folder, set on a
    /// copy of the single-barreled firearm's prefab: hand, off hand, support hand and back keep the placement proven for that
    /// rig. The model was made for it (firing grip at the origin, muzzles along +Z, +Y up).
    /// </summary>
    internal static class DoubleBarreledModels
    {
        internal const string Folder = "double-barreled-firearms";
        internal static readonly string[] MuzzleMarkers = { "MuzzleFirst", "MuzzleSecond" };
        private static readonly Dictionary<string, float[]> Surfaces = new Dictionary<string, float[]>(StringComparer.Ordinal)
        {
            // Metallic and smoothness of the opaque Standard material.
            { "wood", new[] { 0f, 0.30f } }, { "steel", new[] { 0.35f, 0.48f } }, { "brass", new[] { 0.35f, 0.50f } }, { "flint", new[] { 0f, 0.10f } }
        };

        private static GameObject _holder;

        internal static string FileName(FirearmKind kind)
        {
            return kind == FirearmKind.DoubleBarreledPistol ? "double-barreled-pistol" : "double-barreled-musket";
        }

        /// <summary>The model on copies of the given prefabs, in their order. Null when a file is missing or wrong; the reason is logged.</summary>
        internal static GameObject[] Build(ModContext context, FirearmKind kind, params GameObject[] donors)
        {
            var built = new List<GameObject>();
            Mesh mesh = null;
            Texture2D albedo = null;
            try
            {
                if (donors.Any(donor => donor == null)) throw new InvalidDataException("The single-barreled model is missing.");
                string folder = Path.Combine(context.ModEntry.Path, "assets", Folder);
                JObject document = JObject.Parse(File.ReadAllText(Path.Combine(folder, FileName(kind) + "-model.json")));
                mesh = ReadMesh(document, kind);
                albedo = PteranodonAssetRuntime.LoadPainting(Path.Combine(folder, FileName(kind) + "-albedo.png"), "KMG_" + kind + "_Albedo");
                string[] materials = document["materials"].Values<string>().ToArray();
                Vector3[] muzzles = document["muzzles"].Select(value => new Vector3((float)value[0], (float)value[1], (float)value[2])).ToArray();
                Material source = donors[0].GetComponentsInChildren<Renderer>(true).SelectMany(value => value.sharedMaterials).First(value => value != null);
                Material[] surfaces = materials.Select(name => Surface(source, kind, name, albedo)).ToArray();
                if (_holder == null)
                {
                    _holder = new GameObject("KMG_DoubleBarreledModels");
                    _holder.SetActive(false);
                    UnityEngine.Object.DontDestroyOnLoad(_holder);
                }
                foreach (GameObject donor in donors) built.Add(Dress(donor, kind, mesh, surfaces, muzzles));
                return built.ToArray();
            }
            catch (Exception exception)
            {
                foreach (GameObject model in built) UnityEngine.Object.Destroy(model);
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
                if (albedo != null) UnityEngine.Object.Destroy(albedo);
                context.Logger.Failure("assets", "double-barreled-model.failed", kind + " has no model of its own.", exception);
                return null;
            }
        }

        private static Material Surface(Material source, FirearmKind kind, string name, Texture2D albedo)
        {
            float[] values;
            if (!Surfaces.TryGetValue(name, out values)) throw new InvalidDataException("Unknown surface " + name + ".");
            var material = new Material(source) { name = "KMG_" + kind + "_" + name, mainTexture = albedo, color = Color.white };
            material.SetFloat("_Metallic", values[0]);
            material.SetFloat("_Glossiness", values[1]);
            return material;
        }

        private static GameObject Dress(GameObject donor, FirearmKind kind, Mesh mesh, Material[] surfaces, Vector3[] muzzles)
        {
            GameObject model = UnityEngine.Object.Instantiate(donor, _holder.transform, false);
            model.name = "KMG_" + kind + "_" + donor.name;
            Transform root = model.transform;
            Transform grip = Marker(root, WeaponPresentationFrameContract.GripMarker), muzzle = Marker(root, "Muzzle");
            Vector3 forward = Marker(root, WeaponPresentationFrameContract.WeaponForwardMarker).localPosition - grip.localPosition;
            Vector3 up = Marker(root, WeaponPresentationFrameContract.WeaponUpMarker).localPosition - grip.localPosition;
            Quaternion rotation = Quaternion.LookRotation(forward, up);
            Transform old = Marker(root, "Visual");
            old.SetParent(null, false);
            UnityEngine.Object.DestroyImmediate(old.gameObject);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root, false);
            visual.transform.localPosition = grip.localPosition;
            visual.transform.localRotation = rotation;
            visual.layer = model.layer;
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = surfaces;
            Func<Vector3, Vector3> place = point => grip.localPosition + rotation * point;
            // The one marker of the rig stays on the middle between the barrels; each barrel has its own beside it.
            muzzle.localPosition = place((muzzles[0] + muzzles[1]) / 2f);
            Transform butt = Marker(root, WeaponPresentationFrameContract.ButtMarker);
            butt.localPosition = place(new Vector3(0f, 0f, mesh.bounds.min.z));
            for (int barrel = 0; barrel < muzzles.Length; barrel++)
            {
                Transform end = new GameObject(MuzzleMarkers[barrel]).transform;
                end.SetParent(root, false);
                end.localPosition = place(muzzles[barrel]);
                end.localRotation = muzzle.localRotation;
            }
            return model;
        }

        private static Transform Marker(Transform root, string name)
        {
            Transform found = root.Find(name);
            if (found == null) throw new InvalidDataException(root.name + " has no " + name + ".");
            return found;
        }

        private static Mesh ReadMesh(JObject document, FirearmKind kind)
        {
            if ((int)document["schemaVersion"] != 1 || (string)document["model"] != FileName(kind)) throw new InvalidDataException("Another model's mesh.");
            int count = (int)document["vertexCount"];
            int[] groups = document["triangles"].Values<int>().ToArray();
            byte[] data = Convert.FromBase64String((string)document["data"]);
            if (count <= 0 || count > 65535 || groups.Any(group => group < 1) || data.Length != count * 32 + groups.Sum() * 12)
                throw new InvalidDataException("The mesh data has the wrong length.");
            var values = new float[count * 8];
            Buffer.BlockCopy(data, 0, values, 0, count * 32);
            if (values.Any(value => float.IsNaN(value) || Math.Abs(value) > 2f)) throw new InvalidDataException("The mesh holds an impossible value.");
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var coordinates = new Vector2[count];
            for (int index = 0; index < count; index++)
            {
                int at = index * 8;
                points[index] = new Vector3(values[at], values[at + 1], values[at + 2]);
                normals[index] = new Vector3(values[at + 3], values[at + 4], values[at + 5]);
                coordinates[index] = new Vector2(values[at + 6], values[at + 7]);
            }

            var mesh = new Mesh { name = "KMG_" + kind, indexFormat = IndexFormat.UInt16, vertices = points, normals = normals, uv = coordinates, subMeshCount = groups.Length };
            int offset = count * 32;
            for (int group = 0; group < groups.Length; group++)
            {
                var triangles = new int[groups[group] * 3];
                Buffer.BlockCopy(data, offset, triangles, 0, triangles.Length * 4);
                offset += triangles.Length * 4;
                mesh.SetTriangles(triangles, group);
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

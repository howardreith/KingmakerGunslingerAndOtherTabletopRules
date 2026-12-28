using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Which build of an optional provider is loaded. The file hash and module version ID name a build for logs and
    /// recognise the two reference builds. They never qualify any other build: see <see cref="ProviderContract"/>.
    /// </summary>
    internal sealed class ProviderBuild
    {
        internal const string CallOfTheWild = "CallOfTheWild";
        internal const string CallOfTheWildSha256 = "4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915";
        internal const string CallOfTheWildModuleVersionId = "8caab254-aacf-4811-8093-44b9184e6e53";
        internal const string FavoredClass = "ZFavoredClass";
        internal const string FavoredClassSha256 = "dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c";
        internal const string FavoredClassModuleVersionId = "3efd38e7-8682-4b4d-8d53-e368a3664919";
        internal const string Unavailable = "unavailable";

        private static readonly object Gate = new object();
        private static readonly Dictionary<Assembly, ProviderBuild> Known = new Dictionary<Assembly, ProviderBuild>();

        private ProviderBuild(string moduleVersionId, string sha256)
        {
            ModuleVersionId = moduleVersionId;
            Sha256 = sha256;
        }

        internal string ModuleVersionId { get; private set; }
        internal string Sha256 { get; private set; }

        /// <summary>For logs. It names no folder.</summary>
        public override string ToString()
        {
            return "mvid=" + ModuleVersionId + ";sha256=" + Sha256;
        }

        /// <summary>The loaded assembly's identity. A file that was read once is not hashed again.</summary>
        internal static ProviderBuild Of(Assembly assembly)
        {
            if (assembly == null) throw new ArgumentNullException("assembly");
            lock (Gate)
            {
                ProviderBuild build;
                if (Known.TryGetValue(assembly, out build)) return build;
                string location;
                try { location = assembly.Location; }
                catch (NotSupportedException) { location = null; }
                build = new ProviderBuild(assembly.ManifestModule.ModuleVersionId.ToString("D"), FileSha256(location));
                if (build.Sha256 != Unavailable) Known.Add(assembly, build);
                return build;
            }
        }

        /// <summary>Null when this is the only loaded assembly of its name.</summary>
        internal static string DuplicateProblem(IEnumerable<Assembly> loaded, Assembly bound)
        {
            string name = bound.GetName().Name;
            Assembly[] matches = loaded.Where(value => value.GetName().Name == name).ToArray();
            return matches.Length == 1 && ReferenceEquals(matches[0], bound) ? null :
                "assembly-count:" + name + "=" + matches.Length;
        }

        internal static string FileSha256(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return Unavailable;
                using (SHA256 sha = SHA256.Create())
                using (FileStream stream = File.OpenRead(path))
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
            }
            catch (Exception) { return Unavailable; }
        }
    }
}

using System;
using System.IO;

namespace KingmakerGunslinger.Blueprints
{
    /// <summary>
    /// The one validated manifest of the current blueprint library, so that
    /// each module does not read and parse the same ledger again.
    ///
    /// <para>An instance is reused only for the same library object and the
    /// same mod directory; another library or directory loads again. A failed
    /// load is never held. <see cref="BlueprintManifest"/> has no writable
    /// state, so sharing it is safe. A ledger edited on disk while the game
    /// runs is not read again for that library: its blueprints are already
    /// registered from the first reading. Callers that must see the file as it
    /// is now use the strict <see cref="BlueprintManifest.Load"/>.</para>
    /// </summary>
    internal sealed class BlueprintManifestGeneration
    {
        internal static readonly BlueprintManifestGeneration Shared =
            new BlueprintManifestGeneration();

        private readonly object _gate = new object();
        private object _library;
        private string _root;
        private BlueprintManifest _manifest;

        internal BlueprintManifest For(object library, string modDirectory)
        {
            // Without a library or a directory there is no generation to
            // belong to; the strict loader decides, and nothing is held.
            if (library == null || string.IsNullOrWhiteSpace(modDirectory))
                return BlueprintManifest.Load(modDirectory);

            string root = Path.GetFullPath(modDirectory).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            lock (_gate)
            {
                if (_manifest != null && ReferenceEquals(_library, library) &&
                    string.Equals(_root, root, StringComparison.Ordinal))
                    return _manifest;

                BlueprintManifest loaded = BlueprintManifest.Load(modDirectory);
                _library = library;
                _root = root;
                _manifest = loaded;
                return loaded;
            }
        }
    }
}

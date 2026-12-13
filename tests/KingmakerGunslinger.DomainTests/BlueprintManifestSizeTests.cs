using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using KingmakerGunslinger.Blueprints;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The shipped blueprint ledger must fit the loader's own corruption bound.
    ///
    /// <para>This exists because of a real failure. Sprint 18 appended the Ape
    /// and Dire Ape, which took the ledger to 2980 entries and 1,054,189 bytes,
    /// just over the one-mebibyte bound the loader enforced. Every offline gate
    /// passed - repository validation, 2508 domain tests, a clean Release build
    /// and strict package validation - and the mod then failed to initialize in
    /// game, taking Shield Other, Teleportation, Eastern Weapons and Favored
    /// Class down with it, because none of those gates ever compared the file
    /// it ships against the limit the loader applies.</para>
    ///
    /// <para>The ledger is append-only, so it only ever grows. Measuring it
    /// here means the next sprint that crosses the bound is told offline, by a
    /// failing test naming the exact byte counts, rather than by a dead mod.</para>
    /// </summary>
    internal static class BlueprintManifestSizeTests
    {
        internal static void ShippedLedgerFitsTheLoaderBound()
        {
            string path = Path.Combine(Environment.CurrentDirectory,
                "blueprints", "blueprints.json");
            Assertions.True(File.Exists(path),
                "The shipped blueprint ledger must exist at the loader's path.");
            long length;
            using (FileStream stream = File.OpenRead(path))
            {
                length = stream.Length;
            }

            Assertions.True(length > 0,
                "The loader rejects an empty ledger; the shipped one must not be empty.");
            Assertions.True(length <= BlueprintManifest.MaximumManifestBytes,
                "The shipped blueprint ledger is " + length +
                " bytes, past the loader's " + BlueprintManifest.MaximumManifestBytes +
                "-byte bound. The mod will refuse to initialize in game. Raise " +
                "BlueprintManifest.MaximumManifestBytes deliberately, with a reason.");

            // Headroom, so a sprint is warned before it is broken rather than
            // after. The ledger grows by tens of entries per sprint and an
            // entry costs roughly 350 bytes, so a quarter of the bound is many
            // sprints of warning.
            long headroom = BlueprintManifest.MaximumManifestBytes - length;
            Assertions.True(headroom >= BlueprintManifest.MaximumManifestBytes / 4,
                "The shipped blueprint ledger is " + length + " bytes and leaves only " +
                headroom + " bytes under the loader's bound. Raise the bound now, " +
                "before a sprint crosses it in game.");
        }

        internal static void TheCorruptionBoundStillRejectsBothEnds()
        {
            CheckDeployment(null);
        }

        internal static void HardLinkUsesTheDeployedLedger()
        {
            CheckDeployment((path, target) =>
            {
                bool created = Environment.OSVersion.Platform == PlatformID.Win32NT
                    ? CreateHardLinkW(path, target, IntPtr.Zero)
                    : link(target, path) == 0;
                if (!created) throw new Win32Exception(Marshal.GetLastWin32Error());
            });
        }

        internal static void SymbolicLinkUsesTheTargetLength()
        {
            CheckDeployment((path, target) =>
            {
                if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                {
                    if (symlink(target, path) != 0) throw new Win32Exception(Marshal.GetLastWin32Error());
                    return;
                }

                const uint allowUnprivilegedCreate = 2;
                if (CreateSymbolicLinkW(path, target, allowUnprivilegedCreate)) return;
                int error = Marshal.GetLastWin32Error();
                if (error == 87) // Older Windows versions do not recognize the flag.
                {
                    if (CreateSymbolicLinkW(path, target, 0)) return;
                    error = Marshal.GetLastWin32Error();
                }
                if (error == 1314)
                    throw new NotApplicableException("Windows did not grant permission to create a symbolic link.");
                throw new Win32Exception(error);
            });
        }

        private static void CheckDeployment(Action<string, string> createLink)
        {
            string root = Path.Combine(Path.GetTempPath(), "kmg-ledger-" + Path.GetRandomFileName());
            string mod = Path.Combine(root, "mod");
            string path = Path.Combine(mod, "blueprints", "blueprints.json");
            string target = createLink == null ? path : Path.Combine(root, "staged.json");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                Assertions.Throws<FileNotFoundException>(() => BlueprintManifest.Load(mod),
                    "A missing ledger must fail before registration.");
                File.WriteAllBytes(target, new byte[0]);
                if (createLink != null) createLink(path, target);
                Assertions.Throws<InvalidDataException>(() => BlueprintManifest.Load(mod),
                    "An empty ledger must be rejected.");

                // Pad a real ledger with JSON whitespace so even the oversized document parses.
                byte[] ledger = File.ReadAllBytes(BlueprintManifest.RelativeManifestPath);
                File.WriteAllBytes(target, ledger);
                int padding = checked((int)(BlueprintManifest.MaximumManifestBytes - ledger.Length));
                File.AppendAllText(target, new string(' ', padding));
                Assertions.True(BlueprintManifest.Load(mod).Count > 0,
                    "A valid ledger at the exact byte limit must load.");
                File.AppendAllText(target, " ");
                Assertions.Throws<InvalidDataException>(() => BlueprintManifest.Load(mod),
                    "A ledger one byte past the limit must be rejected.");
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        // .NET Framework 4.7 has no managed file-link creation API.
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern bool CreateHardLinkW(string path, string target, IntPtr securityAttributes);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool CreateSymbolicLinkW(string path, string target, uint flags);

        [DllImport("libc", SetLastError = true)]
        private static extern int link(string target, string path);

        [DllImport("libc", SetLastError = true)]
        private static extern int symlink(string target, string path);
    }
}

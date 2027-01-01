using System;
using System.IO;
using System.Text;
using KingmakerGunslinger.Blueprints;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// One library generation reads the ledger once. Another library, another
    /// directory or an earlier failure always goes through the strict loader.
    /// </summary>
    internal static class BlueprintManifestGenerationTests
    {
        internal static void OneLibraryAndRootReadTheLedgerOnce()
        {
            WithDirectory(mod =>
            {
                WriteLedger(mod, null);
                var held = new BlueprintManifestGeneration();
                object library = new object();
                BlueprintManifest first = held.For(library, mod);
                Assertions.True(ReferenceEquals(first, held.For(library, mod)),
                    "Every caller of one library shares the validated manifest.");
                Assertions.True(ReferenceEquals(first, held.For(library, mod + Path.DirectorySeparatorChar)),
                    "UMM's trailing separator names the same directory.");
                // The file is gone, so a second read could only have thrown.
                Delete(mod);
                Assertions.True(ReferenceEquals(first, held.For(library, mod)), "No second read.");
                Assertions.Throws<FileNotFoundException>(() => BlueprintManifest.Load(mod),
                    "The strict loader still reads the file itself.");
            });
        }

        internal static void AnotherLibraryOrRootLoadsAgain()
        {
            WithDirectory(first => WithDirectory(second =>
            {
                WriteLedger(first, null);
                WriteLedger(second, null);
                var held = new BlueprintManifestGeneration();
                object library = new object();
                BlueprintManifest one = held.For(library, first);
                Assertions.False(ReferenceEquals(one, held.For(new object(), first)), "A new library is a new generation.");
                BlueprintManifest two = held.For(library, second);
                Assertions.True(two.FilePath.StartsWith(second, StringComparison.Ordinal),
                    "A manifest never answers for another directory.");
                Delete(second);
                Assertions.Throws<FileNotFoundException>(() => held.For(new object(), second),
                    "A new library cannot use the previous library's manifest.");
                Assertions.False(ReferenceEquals(held.For(null, first), held.For(null, first)),
                    "Without a library nothing is held.");
            }));
        }

        internal static void AFailedLoadIsNeverHeld()
        {
            WithDirectory(mod =>
            {
                var held = new BlueprintManifestGeneration();
                object library = new object();
                Assertions.Throws<ArgumentException>(() => held.For(library, " "), "No directory.");
                Assertions.Throws<FileNotFoundException>(() => held.For(library, mod), "Missing ledger.");
                WriteLedger(mod, text => text.Substring(0, text.Length / 2));
                Assertions.Throws<Newtonsoft.Json.JsonException>(() => held.For(library, mod), "Truncated ledger.");
                Assertions.Throws<Newtonsoft.Json.JsonException>(() => held.For(library, mod), "Still truncated ledger.");
                WriteLedger(mod, null);
                BlueprintManifest good = held.For(library, mod);
                Assertions.True(good.Count > 0, "A repaired ledger loads after failures.");
                Assertions.True(ReferenceEquals(good, held.For(library, mod)), "Only the success is held.");
            });
        }

        internal static void AFailureElsewhereKeepsTheHeldManifest()
        {
            WithDirectory(first => WithDirectory(second =>
            {
                WriteLedger(first, null);
                var held = new BlueprintManifestGeneration();
                object library = new object();
                BlueprintManifest good = held.For(library, first);
                Assertions.Throws<FileNotFoundException>(() => held.For(library, second), "The other root has no ledger.");
                Assertions.True(ReferenceEquals(good, held.For(library, first)), "The first root keeps its own.");
            }));
        }

        internal static void SameLengthEditStaysOutOfTheGenerationAndFailsTheStrictLoad()
        {
            WithDirectory(mod =>
            {
                WriteLedger(mod, null);
                var held = new BlueprintManifestGeneration();
                object library = new object();
                BlueprintManifest good = held.For(library, mod);
                string path = Ledger(mod);
                long length = new FileInfo(path).Length;
                DateTime written = File.GetLastWriteTimeUtc(path);
                WriteLedger(mod, text => text.Replace("\"KMG\"", "\"KMX\""));
                File.SetLastWriteTimeUtc(path, written);
                Assertions.Equal(length, new FileInfo(path).Length, "Same-length edit.");
                Assertions.True(ReferenceEquals(good, held.For(library, mod)),
                    "Registered blueprints keep the ledger they were registered from.");
                Assertions.Throws<InvalidDataException>(() => BlueprintManifest.Load(mod), "The strict loader sees the edit.");
                Assertions.Throws<InvalidDataException>(() => held.For(new object(), mod), "So does a new library.");
            });
        }

        private static string Ledger(string mod)
        {
            return Path.Combine(mod, "blueprints", "blueprints.json");
        }

        private static void Delete(string mod)
        {
            File.Delete(Ledger(mod));
        }

        private static void WriteLedger(string mod, Func<string, string> edit)
        {
            string text = File.ReadAllText(BlueprintManifest.RelativeManifestPath);
            Directory.CreateDirectory(Path.GetDirectoryName(Ledger(mod)));
            File.WriteAllText(Ledger(mod), edit == null ? text : edit(text), new UTF8Encoding(false));
        }

        private static void WithDirectory(Action<string> test)
        {
            string root = Path.Combine(Path.GetTempPath(), "kmg-manifest-" + Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(root);
                test(root);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}

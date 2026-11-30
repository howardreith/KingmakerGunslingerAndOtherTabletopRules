using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace KingmakerGunslinger.DomainTests
{
    internal static class NativeContractIl
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static string text;

        internal static string Text
        {
            get
            {
                return text ?? throw new InvalidOperationException(
                    "The case must declare its native IL dependency at registration.");
            }
        }

        internal static bool TryLoad(string root)
        {
            string folder = Path.Combine(root, "artifacts", "native-contract-il");
            string receiptPath = Path.Combine(folder, "prepared.txt");
            try
            {
                var pins = ReadRecord(Path.Combine(root, "scripts", "native-contract-il.pins"));
                var receipt = ReadRecord(receiptPath);
                if (Require(pins, "format") != "1" || receipt.Count != pins.Count + 2)
                    throw new InvalidDataException("Unsupported native IL receipt format.");

                foreach (var pin in pins)
                    if (!string.Equals(pin.Value, Require(receipt, pin.Key), StringComparison.Ordinal))
                        throw new InvalidDataException("Stale or mismatched receipt field: " + pin.Key + ".");

                string assemblyPath = Require(receipt, "assemblyPath");
                string ildasmPath = Require(receipt, "ildasmPath");
                if (!IsAbsolutePath(assemblyPath) || !IsAbsolutePath(ildasmPath))
                    throw new InvalidDataException("The receipt must name the local source and Ildasm by absolute path.");

                using (var source = File.OpenRead(assemblyPath))
                    VerifySha256(source, assemblyPath, Require(pins, "assemblySha256"));
                using (var tool = File.OpenRead(ildasmPath))
                    VerifySha256(tool, ildasmPath, Require(pins, "ildasmSha256"));

                string outputHash = Require(pins, "outputSha256");
                if (!Regex.IsMatch(outputHash, @"\A[0-9a-f]{64}\z"))
                    throw new InvalidDataException("Invalid output SHA-256 in the native IL pins.");

                string outputPath = Path.Combine(folder, "Assembly-CSharp." + outputHash + ".il");
                using (var output = File.OpenRead(outputPath))
                {
                    VerifySha256(output, outputPath, outputHash);
                    output.Position = 0;
                    using (var reader = new StreamReader(output, Utf8, false))
                        text = reader.ReadToEnd();
                }
                return true;
            }
            catch (Exception exception) when (exception is IOException ||
                exception is InvalidDataException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException)
            {
                Console.Error.WriteLine("Native contract IL setup failed at \"" + receiptPath + "\": " +
                    exception.Message + " From the repository root, run powershell.exe -NoProfile " +
                    "-ExecutionPolicy Bypass -File scripts/Prepare-NativeContractIl.ps1 " +
                    "-AssemblyPath \"<local Managed/Assembly-CSharp.dll>\". See docs/NATIVE-CONTRACT-IL.md.");
                return false;
            }
        }

        private static bool IsAbsolutePath(string path)
        {
            return Path.IsPathRooted(path) &&
                string.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase);
        }

        private static Dictionary<string, string> ReadRecord(string path)
        {
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadLines(path, Utf8))
            {
                int split = line.IndexOf('=');
                if (split < 1 || split == line.Length - 1 || fields.ContainsKey(line.Substring(0, split)))
                    throw new InvalidDataException("Malformed native IL record: " + path + ".");
                fields.Add(line.Substring(0, split), line.Substring(split + 1));
            }
            return fields;
        }

        private static string Require(Dictionary<string, string> record, string key)
        {
            string value;
            if (!record.TryGetValue(key, out value))
                throw new InvalidDataException("Missing native IL record field: " + key + ".");
            return value;
        }

        private static void VerifySha256(Stream stream, string path, string expected)
        {
            using (var sha256 = SHA256.Create())
            {
                string actual = BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                    throw new InvalidDataException("SHA-256 mismatch at \"" + path +
                        "\". Expected " + expected + ", found " + actual + ".");
            }
        }
    }
}

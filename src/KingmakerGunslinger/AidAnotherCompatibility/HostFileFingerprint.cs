using System;
using System.IO;
using System.Security.Cryptography;

namespace KingmakerGunslinger.AidAnotherCompatibility
{
    /// <summary>
    /// The SHA-256 of an optional mod's file, for diagnostics. No admission
    /// check compares it, so the file is only read when someone asks for the
    /// value, and it then describes the bytes on disk at that moment. A file
    /// that cannot be opened still fails here, where the contract is checked.
    /// </summary>
    internal sealed class HostFileFingerprint
    {
        private readonly string _path;
        private string _value;

        internal HostFileFingerprint(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                _value = "missing";
            else
                using (File.OpenRead(path)) _path = path;
        }

        internal string Read()
        {
            if (_value != null) return _value;
            try
            {
                using (SHA256 sha = SHA256.Create())
                using (FileStream stream = File.OpenRead(_path))
                    return _value = BitConverter.ToString(
                        sha.ComputeHash(stream)).Replace("-", string.Empty);
            }
            catch (Exception exception)
            {
                // Not remembered: a later question may succeed.
                return "unreadable:" + exception.GetType().Name;
            }
        }
    }
}

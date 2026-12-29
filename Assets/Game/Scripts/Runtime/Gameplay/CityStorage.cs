using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace TrashEmpire
{
    // Keep the WebGL identity independent of the store, version and URL directory.
    internal sealed class CityStorage
    {
        internal const string Progress = "TrashEmpire.City.v1";
        internal const string Language = "TrashEmpire.Language";
        readonly string mount, root;
        readonly bool usePlayerPrefs;

        public CityStorage()
        {
            usePlayerPrefs=true;
#if UNITY_WEBGL && !UNITY_EDITOR
            mount = "/idbfs";
            root = Path.Combine(mount, "arsalansul-trash-empire");
#endif
        }

        // A separate mount must not read or overwrite the editor's own profile.
        internal CityStorage(string mount)
        {
            this.mount = mount;
            root = Path.Combine(mount, "arsalansul-trash-empire");
        }

        string PathFor(string key) => Path.Combine(root, key == Progress ? "city-v1.json" : "language.txt");

        public string Read(string key, Func<string, bool> valid)
        {
            string local = usePlayerPrefs ? PlayerPrefs.GetString(key, "") : "";
            if (root == null) return valid(local) ? local : null;

            string path = PathFor(key);
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    string value = File.ReadAllText(candidate);
                    if (valid(value)) return value;
                }
                catch (IOException e) { Debug.LogWarning(e.Message); }
            }

            // A deployment may have changed the URL before the first migration.
            string legacy = FindLegacy(key, valid);
            if (legacy == null && valid(local)) legacy = local;
            if (legacy != null) Write(key, legacy);
            return legacy;
        }

        string FindLegacy(string key, Func<string, bool> valid)
        {
            try
            {
                if (!Directory.Exists(mount)) return null;
                var files = Directory.GetDirectories(mount)
                    .Where(d => Guid.TryParseExact(Path.GetFileName(d), "N", out _))
                    .Select(d => Path.Combine(d, "PlayerPrefs"))
                    .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc);
                foreach (string file in files)
                {
                    try
                    {
                        string value = LegacyString(File.ReadAllBytes(file), key);
                        if (value != null && valid(value)) return value;
                    }
                    catch (IOException e) { Debug.LogWarning(e.Message); }
                }
            }
            catch (IOException e) { Debug.LogWarning(e.Message); }
            return null;
        }

        // Unity 6000.3 Web PlayerPrefs stores a byte length or 0x80 + little-endian Int32.
        static string LegacyString(byte[] bytes, string key)
        {
            if (bytes.Length < 17 || Encoding.ASCII.GetString(bytes, 0, 8) != "UnityPrf") return null;
            for (int i = 16; i + key.Length + 2 <= bytes.Length; i++)
            {
                if (bytes[i] != key.Length || Encoding.ASCII.GetString(bytes, i + 1, key.Length) != key) continue;
                int start = i + 1 + key.Length;
                int size = bytes[start++];
                if (size == 0x80)
                {
                    if (bytes.Length - start < 4) return null;
                    size = BitConverter.ToInt32(bytes, start);
                    start += 4;
                }
                if (size <= 0 || size > bytes.Length - start) return null;
                return Encoding.UTF8.GetString(bytes, start, size);
            }
            return null;
        }

        public void Write(string key, string value)
        {
            if (root != null)
            {
                try
                {
                    Directory.CreateDirectory(root);
                    string path = PathFor(key);
                    File.WriteAllText(path + ".tmp", value);
                    if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                    else File.Move(path + ".tmp", path);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
                {
                    if(!usePlayerPrefs) throw;
                    Debug.LogWarning("Web save failed, using PlayerPrefs. " + e.Message);
                }
            }
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }
}

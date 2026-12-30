using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace TrashEmpire
{
    internal interface ISaveStorage
    {
        string Read(string key, Func<string, bool> valid);
        void Write(string key, string value);
    }

    internal static class CityStorage
    {
        internal const string Progress = "TrashEmpire.City.v1";
        internal const string Language = "TrashEmpire.Language";
    }

    internal sealed class PlayerPrefsStorage : ISaveStorage
    {
        public string Read(string key, Func<string, bool> valid)
        {
            string value = PlayerPrefs.GetString(key, "");
            return valid(value) ? value : null;
        }

        public void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }

    internal class FileSaveStorage : ISaveStorage
    {
        readonly string root;
        readonly ISaveStorage fallback;

        internal FileSaveStorage(string root, ISaveStorage fallback = null)
        {
            this.root = root;
            this.fallback = fallback;
        }

        string PathFor(string key) => Path.Combine(root, key == CityStorage.Progress ? "city-v1.json" : "language.txt");

        public string Read(string key, Func<string, bool> valid)
        {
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

            string legacy = FindLegacy(key, valid) ?? fallback?.Read(key, valid);
            if (legacy != null) Write(key, legacy);
            return legacy;
        }

        protected virtual bool AllowFallbackWrite => true;
        protected virtual string FindLegacy(string key, Func<string, bool> valid) => null;

        public void Write(string key, string value)
        {
            try
            {
                Directory.CreateDirectory(root);
                string path = PathFor(key);
                File.WriteAllText(path + ".tmp", value);
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                if (!AllowFallbackWrite || fallback == null) throw;
                Debug.LogWarning("File save failed, using fallback. " + e.Message);
                fallback.Write(key, value);
            }
        }
    }

    internal sealed class WebGLSaveStorage : FileSaveStorage
    {
        readonly string mount;

        internal WebGLSaveStorage(string mount, ISaveStorage fallback = null)
            : base(Path.Combine(mount, "arsalansul-trash-empire"), fallback)
        {
            this.mount = mount;
        }

        // A deployment may have changed the URL before the first migration.
        protected override string FindLegacy(string key, Func<string, bool> valid)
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
    }
}

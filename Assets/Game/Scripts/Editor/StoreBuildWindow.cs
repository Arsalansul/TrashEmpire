using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TrashEmpire.Editor
{
    internal sealed class StoreBuildWindow : EditorWindow
    {
        internal enum Store { Itch, Yandex }
        internal enum Increment { Patch, Minor, Major }

        const string PendingKey = "TrashEmpire.PendingWebBuild";
        static readonly NamedBuildTarget Web = NamedBuildTarget.WebGL;
        static readonly string[] Symbols = Enum.GetNames(typeof(Store))
            .Select(name => name.ToUpperInvariant()).ToArray();
        Increment increment;

        [MenuItem("Tools/Trash Empire/Build Web")]
        static void Open()
        {
            var window = GetWindow<StoreBuildWindow>("Trash Empire");
            window.minSize = new Vector2(410, 180);
        }

        internal static string NextVersion(string current, Increment change)
        {
            if (!Version.TryParse(current, out var v) || v.Build < 0 || v.Revision >= 0)
                throw new FormatException("Player Settings > Version must be major.minor.patch.");
            checked
            {
                return change switch
                {
                    Increment.Patch => $"{v.Major}.{v.Minor}.{v.Build + 1}",
                    Increment.Minor => $"{v.Major}.{v.Minor + 1}.0",
                    Increment.Major => $"{v.Major + 1}.0.0",
                    _ => throw new ArgumentOutOfRangeException(nameof(change))
                };
            }
        }

        static readonly string[] ItchDefines = { "ITCH", "PAY_NONE", "ADS_NONE" };
        static readonly string[] Providers = { "PAY_YANDEX", "PAY_ITCH", "ADS_YANDEX", "ADS_ITCH", "ADS_TEST" };

        internal static string[] SelectSymbols(string[] current, Store store)
        {
            var other = current.Where(s => !Symbols.Contains(s));
            if (store == Store.Itch)
                return other.Except(Providers).Except(ItchDefines).Concat(ItchDefines).ToArray();

            // Clear only the overrides installed by the itch preset when leaving it.
            if (current.Contains("ITCH"))
                other = other.Except(ItchDefines);
            return other.Append(Symbols[(int)store]).ToArray();
        }

        internal static bool MatchesStore(string[] current, Store store) =>
            current.OrderBy(s => s).SequenceEqual(SelectSymbols(current, store).OrderBy(s => s));

        static string Output(Store store, string version) =>
            $"Builds/trash-empire-{version}-web-{store.ToString().ToLowerInvariant()}-release";

        void OnGUI()
        {
            EditorGUILayout.LabelField("WebGL release", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current version", PlayerSettings.bundleVersion);
            increment = (Increment)EditorGUILayout.EnumPopup("Increment", increment);
            string version;
            try { version = NextVersion(PlayerSettings.bundleVersion, increment); }
            catch (Exception e)
            {
                EditorGUILayout.HelpBox(e.Message, MessageType.Error);
                return;
            }
            EditorGUILayout.LabelField("Next version", version);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorGUILayout.HelpBox("Switch to Web in Build Profiles first.", MessageType.Info);
                return;
            }
            if (SessionState.GetString(PendingKey, "") != "")
            {
                EditorGUILayout.HelpBox("Waiting for script compilation…", MessageType.Info);
                if (GUILayout.Button("Cancel queued build")) SessionState.EraseString(PendingKey);
                return;
            }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer))
            {
                foreach (Store store in Enum.GetValues(typeof(Store)))
                {
                    string label = store == Store.Itch ? "itch.io" : "Yandex Games";
                    string defines = store == Store.Itch ? string.Join(", ", ItchDefines) : Symbols[(int)store];
                    if (!GUILayout.Button($"Build {label} + ZIP  ({defines})")) continue;
                    increment = Increment.Patch;
                    Queue(store, version);
                    GUIUtility.ExitGUI();
                }
            }
        }

        static void Queue(Store store, string version)
        {
            PlayerSettings.GetScriptingDefineSymbols(Web, out string[] current);
            string[] selected = SelectSymbols(current, store);
            SessionState.SetString(PendingKey, $"{store}|{PlayerSettings.bundleVersion}|{version}");
            if (current.OrderBy(s => s).SequenceEqual(selected.OrderBy(s => s)))
            {
                EditorApplication.delayCall += Resume;
                return;
            }
            // Unity applies scripting symbols asynchronously. Resume only after the domain reload.
            try { PlayerSettings.SetScriptingDefineSymbols(Web, selected); }
            catch { SessionState.EraseString(PendingKey); throw; }
        }

        [UnityEditor.Callbacks.DidReloadScripts]
        static void AfterReload()
        {
            if (SessionState.GetString(PendingKey, "") != "") EditorApplication.delayCall += Resume;
        }

        static void Resume()
        {
            var request = SessionState.GetString(PendingKey, "");
            if (request == "") return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Resume;
                return;
            }
            SessionState.EraseString(PendingKey);
            var fields = request.Split('|');
            var store = (Store)Enum.Parse(typeof(Store), fields[0]);
            PlayerSettings.GetScriptingDefineSymbols(Web, out string[] current);
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.scriptCompilationFailed ||
                EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL ||
                PlayerSettings.bundleVersion != fields[1] ||
                !MatchesStore(current, store))
                throw new BuildFailedException("Web build cancelled because the project settings changed or compilation failed.");
            Build(store, fields[2]);
        }

        static void Build(Store store, string version)
        {
            string path = Output(store, version);
            if (Directory.Exists(path) || File.Exists(path + ".zip"))
                throw new BuildFailedException($"Output already exists: {path}");
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (!settings) throw new BuildFailedException("Addressables settings missing.");
            var previousMode = settings.BuildAddressablesWithPlayerBuild;
            string previous = PlayerSettings.bundleVersion;
            bool complete = false;
            // Unique staging lets a failed build retry the same version without overwriting an existing release.
            string staging = Path.Combine("Builds", ".staging", Guid.NewGuid().ToString("N"), Path.GetFileName(path));
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(staging));
                PlayerSettings.bundleVersion = version;
                settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.WebGL,
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = staging,
                    options = BuildOptions.None
                });
                if (report == null || report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Web build failed or cancelled. Version remains {previous}.");
                Package(staging);
                Directory.Move(staging, path);
                try { File.Move(staging + ".zip", path + ".zip"); }
                catch { Directory.Move(path, staging); throw; }
                complete = true;
                Debug.Log($"Built {store} {version}: {Path.GetFullPath(path + ".zip")}");
            }
            finally
            {
                if (!complete) PlayerSettings.bundleVersion = previous;
                settings.BuildAddressablesWithPlayerBuild = previousMode;
                AssetDatabase.SaveAssets();
            }
        }

        internal static void Package(string folder)
        {
            if (!File.Exists(Path.Combine(folder, "index.html")) ||
                !File.Exists(Path.Combine(folder, "StreamingAssets", "aa", "settings.json")))
                throw new BuildFailedException("Web build is missing index.html or Addressables.");
            using var archive = ZipFile.Open(folder + ".zip", ZipArchiveMode.Create);
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                string entry = Path.GetRelativePath(folder, file).Replace(Path.DirectorySeparatorChar, '/');
                archive.CreateEntryFromFile(file, entry, System.IO.Compression.CompressionLevel.Fastest);
            }
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace TrashEmpire.Editor
{
    internal sealed class WebSaveSync : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;

            var path = Path.Combine(report.summary.outputPath, "index.html");
            var html = File.ReadAllText(path);
            var updated = EnableSync(html);
#if YANDEX || ADS_YANDEX || PAY_YANDEX
            updated = EnableYandex(updated);
#endif
            if (updated != html) File.WriteAllText(path, updated);
        }

        internal static string EnableYandex(string html)
        {
            const string sdk = "<script src=\"/sdk.js\"></script>";
            const string loader = "script.onload = () => {";
            const string bootstrap = @"<script>
    window.trashEmpireInit = Promise.resolve().then(() => YaGames.init()).then(sdk => {
      if (sdk.environment && sdk.environment.i18n) window.trashEmpireLanguage = sdk.environment.i18n.lang;
      return sdk;
    }).catch(() => null);
  </script>";
            if (html.Contains(bootstrap)) return html;
            if (!html.Contains("</head>") || !html.Contains(loader))
                throw new BuildFailedException("Web template is missing the Yandex startup hook.");
            if (!html.Contains(sdk)) html=html.Replace("</head>", sdk + "\n  </head>");
            // Initialize in parallel with the loader. Keep offline launches playable if the SDK stalls.
            return html.Replace(sdk, sdk + "\n  " + bootstrap)
                .Replace(loader, @"script.onload = async () => {
        await Promise.race([window.trashEmpireInit, new Promise(resolve => setTimeout(resolve, 5000))]);");
        }

        internal static string EnableSync(string html)
        {
            const string enabled = "config.autoSyncPersistentDataPath = true;";
            const string disabled = "// " + enabled;
            if (html.Contains(disabled)) return html.Replace(disabled, enabled);
            if (html.Contains(enabled)) return html;

            // Minimal passes the options inline instead of declaring a config variable.
            const string start = "createUnityInstance(document.querySelector(\"#unity-canvas\"), {";
            const string option = "autoSyncPersistentDataPath: true,";
            if (html.Contains(start))
            {
                if (html.Contains(option)) return html;
                if (!html.Contains("autoSyncPersistentDataPath"))
                    return html.Replace(start, start + "\n        " + option);
            }
            throw new BuildFailedException("Web index.html is missing the persistent data synchronization setting.");
        }
    }
}

using System;
using UnityEngine;

namespace TrashEmpire
{
    internal static class MobileShadows
    {
        [System.Diagnostics.Conditional("UNITY_ANDROID")]
        public static void SkipSmallItem(Component item)
        {
#if !UNITY_EDITOR
            foreach (var mesh in item.GetComponentsInChildren<MeshRenderer>(true))
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
#endif
        }
    }

    // A stale primary file would mask a newer PlayerPrefs fallback after a failed write.
    internal sealed class AndroidSaveStorage : FileSaveStorage
    {
        public AndroidSaveStorage(string root, ISaveStorage legacy) : base(root, legacy) {}
        protected override bool AllowFallbackWrite => false;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // elapsedRealtime includes deep sleep. Keep the UTC anchor across pause/resume.
    internal sealed class AndroidTimeProvider : ITimeProvider, IDisposable
    {
        readonly AndroidJavaClass clock = new AndroidJavaClass("android.os.SystemClock");
        readonly long offset;
        long Elapsed => clock.CallStatic<long>("elapsedRealtime");
        public AndroidTimeProvider() => offset = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - Elapsed;
        public long UnixSeconds => (offset + Elapsed) / 1000;
        public void Dispose() => clock.Dispose();
    }
#endif
}

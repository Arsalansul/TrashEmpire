#if UNITY_ANDROID && !UNITY_EDITOR && (DEVELOPMENT_BUILD || TRASH_FRAME_STATS)
using UnityEngine;
using UnityEngine.UI;

namespace TrashEmpire
{
    internal sealed class FrameStats : MonoBehaviour
    {
        Text label;
        double start, last, peak;
        int frames;

        void Awake()
        {
            var root = new GameObject("Frame diagnostics", typeof(Canvas));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var panel = new GameObject("Stats", typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(root.transform, false);
            panel.color = new Color(0, 0, 0, .72f);
            panel.raycastTarget = false;
            var rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            label = new GameObject("Timings", typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(rect, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            ResetWindow();
        }

        void OnApplicationPause(bool paused) { if (!paused) ResetWindow(); }
        void ResetWindow()
        {
            start = last = Time.realtimeSinceStartupAsDouble;
            frames = 0;
            peak = 0;
        }

        void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            peak = System.Math.Max(peak, now - last);
            last = now;
            frames++;
            double elapsed = now - start;
            if (elapsed < .5) return;
            int size = Mathf.Clamp(Screen.height / 44, 14, 42);
            var rect = (RectTransform)label.transform.parent;
            rect.sizeDelta = new Vector2(size * 18, size * 1.5f);
            rect.anchoredPosition = new Vector2(0, Screen.safeArea.yMin + 4);
            label.fontSize = size;
            label.text = $"{frames / elapsed:F0} FPS   {elapsed * 1000 / frames:F1} ms   max {peak * 1000:F1} ms";
            ResetWindow();
        }
    }
}
#endif

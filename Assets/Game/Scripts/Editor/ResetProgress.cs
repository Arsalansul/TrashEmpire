using UnityEditor;
using UnityEngine;

namespace TrashEmpire.Editor
{
    internal static class ResetProgress
    {
        const string Menu = "Tools/Trash Empire/Reset Progress...";

        // The running shift writes its snapshot on exit.
        [MenuItem(Menu, true)]
        static bool CanReset() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu, false, 100)]
        static void Reset()
        {
            if (!CanReset()) return;
            if (!PlayerPrefs.HasKey(CityStorage.Progress))
            {
                EditorUtility.DisplayDialog("Trash Empire", "В редакторе нет сохранённой игры.", "ОК");
                return;
            }

            if (!EditorUtility.DisplayDialog("Сбросить прогресс Trash Empire?",
                "Город, деньги, улучшения и обучение будут сброшены в редакторе. " +
                "Язык и сохранения в браузере останутся без изменений. Отменить сброс нельзя.",
                "Сбросить прогресс", "Отмена")) return;

            PlayerPrefs.DeleteKey(CityStorage.Progress);
            PlayerPrefs.Save();
            Debug.Log("Trash Empire — прогресс в редакторе сброшен.");
        }
    }
}

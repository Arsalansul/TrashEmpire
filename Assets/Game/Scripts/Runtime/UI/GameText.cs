using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace TrashEmpire
{
    internal sealed class GameText
    {
        readonly ISaveStorage storage;
        readonly ShiftConfig config;
        StringTable table;
        CultureInfo culture;
        public event Action Changed;

        [VContainer.Inject]
        public GameText(ShiftConfig config, ISaveStorage storage, IGamePlatform platform=null)
        {
            this.config = config;
            this.storage = storage;
            var saved=storage.Read(CityStorage.Language, value => value is "en" or "ru");
            Select((saved ?? DefaultLanguage(platform?.Language))=="en" ? config.english : config.russian);
        }

        // Only an explicit choice is persisted, so a new portal locale takes effect on reload.
        static string DefaultLanguage(string language) => language switch {
            null or "" or "ru" or "be" or "kk" or "uk" or "uz" => "ru",
            _ => "en"
        };

        public bool Russian => table == config.russian;

        public string this[string key] => table.GetEntry(key)?.Value ?? key;

        public string Format(string key, params object[] values) =>
            string.Format(culture, this[key], values);

        public void Toggle()
        {
            Select(table == config.russian ? config.english : config.russian);
            storage.Write(CityStorage.Language, table.LocaleIdentifier.Code);
            Changed?.Invoke();
        }

        void Select(StringTable language)
        {
            table = language;
            culture = table.LocaleIdentifier.CultureInfo ?? CultureInfo.InvariantCulture;
        }
    }
}

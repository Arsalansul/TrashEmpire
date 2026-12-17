using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace TrashEmpire
{
    internal sealed class GameText
    {
        readonly CityStorage storage;
        readonly ShiftConfig config;
        StringTable table;
        CultureInfo culture;
        public event Action Changed;

        [VContainer.Inject]
        public GameText(ShiftConfig config, CityStorage storage)
        {
            this.config = config;
            this.storage = storage;
            Select(storage.Read(CityStorage.Language, value => value is "en" or "ru") == "en" ? config.english : config.russian);
        }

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

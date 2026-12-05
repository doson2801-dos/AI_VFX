using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    public sealed partial class SlotFiveGame
    {
        private const string LanguagePref = "SF.Language";
        private const string DefaultLanguage = "en";
        private const string VietnameseLanguage = "vi";

        [Serializable]
        private sealed class LanguageEntry
        {
            public string key;
            public string text;
            public string[] lines;
        }

        [Serializable]
        private sealed class LanguageTable
        {
            public LanguageEntry[] entries;
        }

        private readonly Dictionary<string, LanguageEntry> _defaultCopy = new Dictionary<string, LanguageEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, LanguageEntry> _translatedCopy = new Dictionary<string, LanguageEntry>(StringComparer.Ordinal);
        private string _language;
        private RectTransform _languageOptions;
        private Button _vietnameseButton, _englishButton, _homeSettingsButton;

        private void LoadLanguagePreference()
        {
            string saved = PlayerPrefs.GetString(LanguagePref);
            _language = saved == VietnameseLanguage || saved == DefaultLanguage
                ? saved
                : Application.systemLanguage == SystemLanguage.Vietnamese ? VietnameseLanguage : DefaultLanguage;
            ReadLanguageTable(DefaultLanguage, _defaultCopy);
            ReadSelectedLanguage();
            MetaText.Lookup = k => HasLangKey(k) ? L(k) : null;     // meta screens read the language table (QA đợt C)
        }

        private static void ReadLanguageTable(string code, Dictionary<string, LanguageEntry> target)
        {
            var asset = Resources.Load<TextAsset>("SlotFive/Language/" + code);
            LanguageTable table;
            try
            {
                table = asset != null ? JsonUtility.FromJson<LanguageTable>(asset.text) : null;
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning($"[SlotFive] Invalid language table {code}: {error.Message}");
                return;
            }
            if (table?.entries == null)
            {
                Debug.LogWarning($"[SlotFive] Missing language table: {code}.");
                return;
            }
            foreach (var entry in table.entries)
                if (entry != null && !string.IsNullOrEmpty(entry.key)) target[entry.key] = entry;
        }

        private void ReadSelectedLanguage()
        {
            _translatedCopy.Clear();
            if (_language != DefaultLanguage) ReadLanguageTable(_language, _translatedCopy);
        }

        private string L(string key, string fallback = null)
        {
            if (_translatedCopy.TryGetValue(key, out var local) && !string.IsNullOrEmpty(local.text)) return local.text;
            if (_defaultCopy.TryGetValue(key, out var english) && !string.IsNullOrEmpty(english.text)) return english.text;
            return fallback ?? key;
        }

        private string LF(string key, params object[] args) => string.Format(L(key), args);

        /// <summary>The key is in the selected or the default table.</summary>
        private bool HasLangKey(string key) => _translatedCopy.ContainsKey(key) || _defaultCopy.ContainsKey(key);

        private string[] StoryLines(string key)
        {
            if (_translatedCopy.TryGetValue(key, out var local) && local.lines?.Length > 0) return local.lines;
            return _defaultCopy.TryGetValue(key, out var english) ? english.lines : null;
        }

        private void BindLanguageOptions()
        {
            var window = Need<RectTransform>(_settings, "Window");
            _languageOptions = SlotFiveUi.Node("LanguageOptions", window);
            SlotFiveUi.Place(_languageOptions, SlotFiveLayout.SettingsLanguage);
            Caption("Title", _languageOptions, SlotFiveLayout.SettingsLanguageTitle, "", 24, CaptionColor);
            var vietnamese = MakeButton("Vietnamese", _languageOptions, SlotFiveLayout.SettingsLanguageVi, null, "Tiếng Việt", 20);
            var english = MakeButton("English", _languageOptions, SlotFiveLayout.SettingsLanguageEn, null, "English", 20);
            _vietnameseButton = vietnamese.transform.parent.GetComponent<Button>();
            _englishButton = english.transform.parent.GetComponent<Button>();
            _vietnameseButton.onClick.AddListener(() => ChangeLanguage(VietnameseLanguage));
            _englishButton.onClick.AddListener(() => ChangeLanguage(DefaultLanguage));

            if (ForestOn)
            {
                var gear = MakeButton("sf-home-settings", _forest, SlotFiveLayout.ForestSettingsBtn, settingsBtnSprite, settingsBtnSprite == null ? "⚙" : "", 24);
                _homeSettingsButton = gear.transform.parent.GetComponent<Button>();
                _homeSettingsButton.onClick.AddListener(OpenSettings);
            }
            RefreshLanguageLabels();
        }

        private void ChangeLanguage(string code)
        {
            if (code == _language) return;
            _language = code;
            ReadSelectedLanguage();
            PlayerPrefs.SetString(LanguagePref, code);
            PlayerPrefs.Save();
            RefreshLanguageLabels();
            if (ForestOn) RefreshForest();
            SetSettings(SettingsOpen);
        }

        private static void SetLocalizedLabel(Transform root, string path, string value)
        {
            var label = root.Find(path)?.GetComponent<Text>();
            if (label != null) label.text = value;
        }

        private void RefreshLanguageLabels()
        {
            SetLocalizedLabel(_settings, "Window/Title/Text/Label", L("settings.title"));
            SetLocalizedLabel(_settings, "Window/sf-replay/Label", L("settings.replay"));
            SetLocalizedLabel(_settings, "Window/sf-home/Label", L("settings.home"));
            SetLocalizedLabel(_settings, "Window/sf-settings-close/Label", L("common.close"));
            SetLocalizedLabel(_languageOptions, "Title/Label", L("settings.language"));
            _vietnameseButton.interactable = _language != VietnameseLanguage;
            _englishButton.interactable = _language != DefaultLanguage;

            if (!ForestOn) return;
            ApplyMetaLanguage();
            if (MetaBound) RefreshMeta();
            SetLocalizedLabel(_forest, "Card/Tag/Text/Label", L("forest.map"));
            SetLocalizedLabel(_forest, "Slot/Tag/Text/Label", L("forest.slot"));
            SetLocalizedLabel(_forest, "Slot/PlateText/Label", L("forest.slot"));
            SetLocalizedLabel(_forest, "HeroChip/Name/Label", L("forest.hero"));
            SetLocalizedLabel(_forest, "HomeHud/Name/Label", L("forest.hero"));
            SetLocalizedLabel(_forest, "sf-forest-spin/Label", L("forest.spin"));
            SetLocalizedLabel(_forest, "sf-forest-home/Label", L("forest.claim"));
            for (int i = 0; i < 3; i++)
                SetLocalizedLabel(_forest, $"Card/MarkText{i}/Label", L($"forest.tier.{i + 1}"));
        }
    }
}

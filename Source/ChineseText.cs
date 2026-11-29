using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using Newtonsoft.Json;
using UnityEngine;

namespace DebugModPlus;

internal static class ChineseText {
    internal sealed class LanguageOption {
        internal readonly string Code;
        internal readonly string DisplayName;
        internal LanguageOption(string code, string displayName) { Code = code; DisplayName = displayName; }
    }
    // Add a language here and embed Resources/languages/<code>.json in the project.
    internal static readonly LanguageOption[] Languages = {
        new("en", "English"), new("zh-CN", "简体中文")
    };
    private static Font? font;
    private static ConfigEntry<string> language = null!;
    private static readonly Dictionary<string, Dictionary<string, string>> translations = new();
    internal static Font Font => font ??= UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "Noto Sans CJK SC", "Arial Unicode MS" }, 20);
    internal static string CurrentCode => language?.Value ?? "en";
    internal static string CurrentName {
        get {
            foreach (var option in Languages) if (option.Code == CurrentCode) return option.DisplayName;
            return "English";
        }
    }
    internal static void Initialize(ConfigFile config) {
        language = config.Bind("Localization", "Language", "zh-CN", "UI language code; unsupported languages fall back to English. Changes apply immediately.");
        translations.Clear();
        foreach (var option in Languages) {
            if (option.Code == "en") continue;
            try {
                using var stream = typeof(ChineseText).Assembly.GetManifestResourceStream($"DebugModPlus.languages.{option.Code}.json") ?? throw new InvalidOperationException($"Translation resource missing: {option.Code}");
                using var reader = new StreamReader(stream);
                translations[option.Code] = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd()) ?? new();
            } catch (Exception error) { Log.Error($"Unable to load localization: {error}"); }
        }
    }
    internal static string T(string english) => translations.TryGetValue(CurrentCode, out var dict) && dict.TryGetValue(english, out var value) && !string.IsNullOrWhiteSpace(value) ? value : english;
    internal static string Format(string english, params object[] args) => string.Format(T(english), args);
    internal static void SelectLanguage(string code) {
        foreach (var option in Languages) if (option.Code == code) { language.Value = code; return; }
    }
    internal static string Action(string value) => T(value);
    internal static string SaveMode(string value) => T(value);
}

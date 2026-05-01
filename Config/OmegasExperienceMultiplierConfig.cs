using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx.Configuration;

namespace OmegasExperienceMultiplier;

internal static class OmegasExperienceMultiplierConfig
{
    internal static ConfigEntry<bool> EnableExperienceMultiplier = null!;
    internal static ConfigEntry<float> ExperienceMultiplier = null!;
    internal static ConfigEntry<string> ElementMultipliers = null!;
    internal static string XmlPath { get; private set; } = string.Empty;
    internal static string TranslationXlsxPath { get; private set; } = string.Empty;

    private static readonly Dictionary<int, float> ElementMultiplierCache = new Dictionary<int, float>();

    internal static void LoadConfig(ConfigFile config)
    {
        EnableExperienceMultiplier = config.Bind(
            section: ModInfo.Name,
            key: "Enable Experience Multiplier",
            defaultValue: true,
            description: "Controls whether positive element EXP gains are multiplied before vanilla EXP processing runs.\n" +
                         "正のエレメントEXP獲得に、バニラのEXP処理が実行される前に倍率を適用するかどうかを設定します。\n" +
                         "控制是否在原版EXP处理运行前，对正数元素EXP获取应用倍率。"
        );

        ExperienceMultiplier = config.Bind(
            section: ModInfo.Name,
            key: "Experience Multiplier",
            defaultValue: 2.0f,
            description: "Multiplies positive raw element EXP before vanilla EXP processing runs.\n" +
                         "Values below 0 are treated as 0. A value of 1 keeps vanilla EXP unchanged.\n" +
                         "Very large results are clamped to a vanilla-safe maximum value.\n" +
                         "正の生エレメントEXPに、バニラのEXP処理が実行される前に倍率を適用します。\n" +
                         "0未満の値は0として扱われます。1にするとバニラのEXPから変更されません。\n" +
                         "非常に大きな結果は、バニラ処理で安全な最大値に制限されます。\n" +
                         "在原版EXP处理运行前，对正数原始元素EXP应用倍率。\n" +
                         "低于0的值会按0处理。值为1时保持原版EXP不变。\n" +
                         "非常大的结果会限制在对原版处理安全的最大值。"
        );

        ElementMultipliers = config.Bind(
            section: ModInfo.Name,
            key: "Element Multipliers",
            defaultValue: string.Empty,
            description: "Optional per-element EXP multipliers in the format elementId=multiplier;elementId=multiplier, for example 261=3;72=0.5.\n" +
                         "Configured elements use their own multiplier. Unlisted elements use Experience Multiplier.\n" +
                         "Values below 0 are treated as 0. A value of 1 keeps vanilla EXP unchanged for that element.\n" +
                         "要素ごとの任意のEXP倍率です。形式は elementId=multiplier;elementId=multiplier です（例: 261=3;72=0.5）。\n" +
                         "設定された要素は専用の倍率を使用します。未設定の要素は Experience Multiplier を使用します。\n" +
                         "0未満の値は0として扱われます。1にすると、その要素はバニラのEXPから変更されません。\n" +
                         "可选的按元素EXP倍率，格式为 elementId=multiplier;elementId=multiplier，例如 261=3;72=0.5。\n" +
                         "已配置的元素使用自己的倍率。未列出的元素使用 Experience Multiplier。\n" +
                         "低于0的值会按0处理。值为1时，该元素保持原版EXP不变。"
        );

        RefreshElementMultiplierCache();
        ElementMultipliers.SettingChanged += (_, _) =>
        {
            RefreshElementMultiplierCache();
        };
    }

    internal static bool TryGetElementMultiplier(int elementId, out float multiplier)
    {
        return ElementMultiplierCache.TryGetValue(key: elementId, value: out multiplier);
    }

    internal static List<KeyValuePair<int, float>> GetElementMultipliers()
    {
        return ElementMultiplierCache
            .OrderBy(keySelector: pair => pair.Key)
            .ToList();
    }

    internal static void SetElementMultiplier(int elementId, float multiplier)
    {
        Dictionary<int, float> multipliers = new Dictionary<int, float>(ElementMultiplierCache)
        {
            [elementId] = multiplier
        };
        SaveElementMultipliers(multipliers: multipliers);
    }

    internal static void RemoveElementMultiplier(int elementId)
    {
        Dictionary<int, float> multipliers = new Dictionary<int, float>(ElementMultiplierCache);
        if (multipliers.Remove(key: elementId) == false)
        {
            return;
        }

        SaveElementMultipliers(multipliers: multipliers);
    }

    internal static void ClearElementMultipliers()
    {
        if (HasElementMultiplierConfigText() == false)
        {
            return;
        }

        ElementMultipliers.Value = string.Empty;
    }

    internal static bool HasElementMultiplierConfigText()
    {
        string rawValue = ElementMultipliers.Value ?? string.Empty;
        return string.IsNullOrWhiteSpace(value: rawValue) == false;
    }

    private static void RefreshElementMultiplierCache()
    {
        ElementMultiplierCache.Clear();

        string rawValue = ElementMultipliers.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value: rawValue) == true)
        {
            return;
        }

        List<string> invalidEntries = new List<string>();
        string[] entries = rawValue.Split(separator: new[] { ';' }, options: StringSplitOptions.RemoveEmptyEntries);
        foreach (string entry in entries)
        {
            string trimmedEntry = entry.Trim();
            string[] parts = trimmedEntry.Split(separator: new[] { '=' }, count: 2, options: StringSplitOptions.None);
            if (parts.Length != 2 ||
                int.TryParse(s: parts[0].Trim(), result: out int elementId) == false ||
                float.TryParse(
                    s: parts[1].Trim(),
                    style: NumberStyles.Float,
                    provider: CultureInfo.InvariantCulture,
                    result: out float multiplier) == false ||
                float.IsNaN(f: multiplier) == true ||
                float.IsInfinity(f: multiplier) == true)
            {
                invalidEntries.Add(item: trimmedEntry);
                continue;
            }

            ElementMultiplierCache[elementId] = multiplier;
        }

        if (invalidEntries.Count > 0)
        {
            string entryLabel = "entries";
            if (invalidEntries.Count == 1)
            {
                entryLabel = "entry";
            }

            OmegasExperienceMultiplier.LogDebug(
                message: $"Ignored invalid Element Multipliers {entryLabel}: {string.Join(separator: "; ", values: invalidEntries)}"
            );
        }
    }

    private static void SaveElementMultipliers(Dictionary<int, float> multipliers)
    {
        ElementMultipliers.Value = string.Join(
            separator: ";",
            values: multipliers
                .OrderBy(keySelector: pair => pair.Key)
                .Select(selector: pair => $"{pair.Key}={FormatMultiplier(value: pair.Value)}"));
    }

    internal static string FormatMultiplier(float value)
    {
        return value.ToString(format: "G9", provider: CultureInfo.InvariantCulture);
    }

    internal static void InitializeXmlPath(string xmlPath)
    {
        if (File.Exists(path: xmlPath))
        {
            XmlPath = xmlPath;
        }
        else
        {
            XmlPath = string.Empty;
        }
    }

    internal static void InitializeTranslationXlsxPath(string xlsxPath)
    {
        if (File.Exists(path: xlsxPath))
        {
            TranslationXlsxPath = xlsxPath;
        }
        else
        {
            TranslationXlsxPath = string.Empty;
        }
    }
}

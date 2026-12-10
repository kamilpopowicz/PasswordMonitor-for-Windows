using System.Globalization;
using System.Xml.Linq;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Localization;

namespace PasswordMonitor.Windows.App.Services;

public sealed class LocalizationService
{
    private readonly Dictionary<string, Dictionary<string, string>> _catalogs = new(StringComparer.OrdinalIgnoreCase);

    public LocalizationService(string? baseDirectory = null)
    {
        string root = string.IsNullOrWhiteSpace(baseDirectory) ? AppContext.BaseDirectory : baseDirectory;
        LoadCatalog("en-US", Path.Combine(root, "Strings", "en-US", "Resources.resw"));
        LoadCatalog("pl-PL", Path.Combine(root, "Strings", "pl-PL", "Resources.resw"));
        CurrentLanguageCode = ResolveInitialLanguage();
    }

    public string CurrentLanguageCode { get; private set; }

    public CultureInfo CurrentCulture =>
        CurrentLanguageCode.StartsWith("pl", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo("pl-PL")
            : CultureInfo.GetCultureInfo("en-US");

    public bool IsPolish => CurrentLanguageCode.StartsWith("pl", StringComparison.OrdinalIgnoreCase);

    public event EventHandler? LanguageChanged;

    public void SetLanguage(string languageCode)
    {
        string normalized = NormalizeLanguage(languageCode);
        if (!string.Equals(CurrentLanguageCode, normalized, StringComparison.OrdinalIgnoreCase))
        {
            CurrentLanguageCode = normalized;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string GetString(string key)
    {
        if (_catalogs.TryGetValue(CurrentLanguageCode, out Dictionary<string, string>? active)
            && active.TryGetValue(key, out string? value))
        {
            return value;
        }

        if (_catalogs.TryGetValue("en-US", out Dictionary<string, string>? fallback)
            && fallback.TryGetValue(key, out string? fallbackValue))
        {
            return fallbackValue;
        }

        return key;
    }

    public string Format(string key, params object[] args)
    {
        string template = GetString(key);
        return string.Format(CurrentCulture, template, args);
    }

    public string FormatRemainingUnit(RemainingDisplayUnit unit)
    {
        (string oneKey, string fewKey, string manyKey) = unit.Kind switch
        {
            RemainingUnitKind.Minutes => ("UnitMinuteOne", "UnitMinuteFew", "UnitMinuteMany"),
            RemainingUnitKind.Hours => ("UnitHourOne", "UnitHourFew", "UnitHourMany"),
            _ => ("UnitDayOne", "UnitDayFew", "UnitDayMany")
        };

        string pattern = PolishPluralFormatter.SelectForm(
            unit.Value,
            IsPolish,
            GetString(oneKey),
            GetString(fewKey),
            GetString(manyKey));

        return string.Format(CurrentCulture, pattern, unit.Value);
    }

    private void LoadCatalog(string locale, string filePath)
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(filePath))
        {
            XDocument doc = XDocument.Load(filePath);
            foreach (XElement data in doc.Descendants("data"))
            {
                string? name = data.Attribute("name")?.Value;
                string? value = data.Element("value")?.Value;
                if (!string.IsNullOrWhiteSpace(name) && value is not null)
                {
                    entries[name] = value;
                }
            }
        }

        _catalogs[locale] = entries;
    }

    private static string ResolveInitialLanguage()
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("pl", StringComparison.OrdinalIgnoreCase)
            ? "pl-PL"
            : "en-US";
    }

    private static string NormalizeLanguage(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Equals("system", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveInitialLanguage();
        }

        return code.StartsWith("pl", StringComparison.OrdinalIgnoreCase) ? "pl-PL" : "en-US";
    }
}

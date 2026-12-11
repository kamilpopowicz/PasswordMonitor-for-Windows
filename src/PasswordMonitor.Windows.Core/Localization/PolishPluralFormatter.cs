namespace PasswordMonitor.Windows.Core.Localization;

public enum PluralCategory
{
    One,
    Few,
    Many
}

public static class PolishPluralFormatter
{
    /// <summary>
    /// Classifies an integer according to Polish CLDR cardinal plural rules:
    /// 1 -> One (1 dzień); 2-4, 22-24, ... (excluding 12-14) -> Few (2 dni); else Many (0 dni, 5 dni, 12 dni).
    /// </summary>
    public static PluralCategory GetPolishCategory(int count)
    {
        int abs = Math.Abs(count);
        if (abs == 1)
        {
            return PluralCategory.One;
        }

        int mod10 = abs % 10;
        int mod100 = abs % 100;
        if (mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14)
        {
            return PluralCategory.Few;
        }

        return PluralCategory.Many;
    }

    public static PluralCategory GetEnglishCategory(int count)
    {
        return Math.Abs(count) == 1 ? PluralCategory.One : PluralCategory.Many;
    }

    public static string SelectForm(int count, bool isPolish, string oneForm, string fewForm, string manyForm)
    {
        PluralCategory category = isPolish ? GetPolishCategory(count) : GetEnglishCategory(count);
        return category switch
        {
            PluralCategory.One => oneForm,
            PluralCategory.Few => fewForm,
            _ => manyForm
        };
    }
}

using System.Globalization;

namespace PasswordMonitor.Windows.Core.Domain;

public enum HolidayRegion
{
    Auto,
    Pl,
    Us,
    Gb,
    De,
    Cz,
    Sk,
    Hu,
    WeekendsOnly
}

public sealed record WorkdayAlertConfig
{
    public const string EnabledKey = "workday_shift_enabled";
    public const string RegionKey = "workday_holiday_region";
    public const string ExtraBufferKey = "workday_extra_buffer";

    public const bool DefaultEnabled = true;
    public const HolidayRegion DefaultRegion = HolidayRegion.Auto;
    public const int DefaultExtraWorkdayBuffer = 1;
    public const int MinExtraWorkdayBuffer = 0;
    public const int MaxExtraWorkdayBuffer = 5;

    public static WorkdayAlertConfig Defaults { get; } = new();

    public bool IsEnabled { get; init; }
    public HolidayRegion Region { get; init; }
    public int ExtraWorkdayBuffer { get; init; }

    public WorkdayAlertConfig(
        bool isEnabled = DefaultEnabled,
        HolidayRegion region = DefaultRegion,
        int extraWorkdayBuffer = DefaultExtraWorkdayBuffer)
    {
        IsEnabled = isEnabled;
        Region = region;
        ExtraWorkdayBuffer = Math.Clamp(extraWorkdayBuffer, MinExtraWorkdayBuffer, MaxExtraWorkdayBuffer);
    }
}

/// <summary>
/// Zero-network, deterministic public holiday calendar and workday-aware warning threshold calculator.
/// Parity implementation of macOS PasswordMonitorCore/HolidayCalendarProvider.swift.
/// </summary>
public static class HolidayCalendarProvider
{
    private readonly record struct MonthDay(int Month, int Day);

    public static IReadOnlyList<HolidayRegion> AllRegions { get; } =
    [
        HolidayRegion.Auto,
        HolidayRegion.Pl,
        HolidayRegion.Us,
        HolidayRegion.Gb,
        HolidayRegion.De,
        HolidayRegion.Cz,
        HolidayRegion.Sk,
        HolidayRegion.Hu,
        HolidayRegion.WeekendsOnly
    ];

    public static string ToConfigValue(HolidayRegion region) => region switch
    {
        HolidayRegion.Auto => "auto",
        HolidayRegion.Pl => "pl",
        HolidayRegion.Us => "us",
        HolidayRegion.Gb => "gb",
        HolidayRegion.De => "de",
        HolidayRegion.Cz => "cz",
        HolidayRegion.Sk => "sk",
        HolidayRegion.Hu => "hu",
        HolidayRegion.WeekendsOnly => "weekendsOnly",
        _ => "auto"
    };

    public static bool TryParseRegion(string? rawValue, out HolidayRegion region)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            region = HolidayRegion.Auto;
            return false;
        }

        switch (rawValue.Trim().ToLowerInvariant())
        {
            case "auto":
                region = HolidayRegion.Auto;
                return true;
            case "pl":
                region = HolidayRegion.Pl;
                return true;
            case "us":
                region = HolidayRegion.Us;
                return true;
            case "gb":
            case "uk":
                region = HolidayRegion.Gb;
                return true;
            case "de":
                region = HolidayRegion.De;
                return true;
            case "cz":
                region = HolidayRegion.Cz;
                return true;
            case "sk":
                region = HolidayRegion.Sk;
                return true;
            case "hu":
                region = HolidayRegion.Hu;
                return true;
            case "weekendsonly":
            case "weekends_only":
                region = HolidayRegion.WeekendsOnly;
                return true;
            default:
                region = HolidayRegion.Auto;
                return false;
        }
    }

    public static HolidayRegion FromRegionCode(string? regionCode)
    {
        if (string.IsNullOrWhiteSpace(regionCode))
        {
            return HolidayRegion.WeekendsOnly;
        }

        return regionCode.Trim().ToUpperInvariant() switch
        {
            "PL" => HolidayRegion.Pl,
            "US" => HolidayRegion.Us,
            "GB" or "UK" => HolidayRegion.Gb,
            "DE" => HolidayRegion.De,
            "CZ" => HolidayRegion.Cz,
            "SK" => HolidayRegion.Sk,
            "HU" => HolidayRegion.Hu,
            _ => HolidayRegion.WeekendsOnly
        };
    }

    public static HolidayRegion ResolvedRegion(HolidayRegion region, CultureInfo? culture = null)
    {
        if (region != HolidayRegion.Auto)
        {
            return region;
        }

        string? twoLetterRegion = TryExtractTwoLetterRegion(culture);
        return FromRegionCode(twoLetterRegion);
    }

    /// <summary>
    /// Anonymous Gregorian algorithm (Meeus/Jones/Butcher) for Easter Sunday.
    /// </summary>
    public static (int Month, int Day) EasterSunday(int year)
    {
        int a = year % 19;
        int b = year / 100;
        int c = year % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31;
        int day = ((h + l - 7 * m + 114) % 31) + 1;
        return (month, day);
    }

    public static bool IsPublicHoliday(
        DateTimeOffset date,
        HolidayRegion region,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateOnly localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(date, tz).DateTime);
        return IsPublicHoliday(localDate, region, culture);
    }

    public static bool IsPublicHoliday(
        DateOnly date,
        HolidayRegion region,
        CultureInfo? culture = null)
    {
        HolidayRegion effectiveRegion = ResolvedRegion(region, culture);
        if (effectiveRegion == HolidayRegion.WeekendsOnly)
        {
            return false;
        }

        HashSet<MonthDay> holidays = GetHolidayDates(date.Year, effectiveRegion);
        return holidays.Contains(new MonthDay(date.Month, date.Day));
    }

    public static bool IsNonWorkingDay(
        DateTimeOffset date,
        HolidayRegion region,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateOnly localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(date, tz).DateTime);
        return IsNonWorkingDay(localDate, region, culture);
    }

    public static bool IsNonWorkingDay(
        DateOnly date,
        HolidayRegion region,
        CultureInfo? culture = null)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return true;
        }

        return IsPublicHoliday(date, region, culture);
    }

    /// <summary>
    /// Computes effective warning threshold (in calendar days) taking weekends and public holidays into account.
    /// If the first day of the warning window (startOfDay(expirationDate) - baseThreshold) is a non-working day,
    /// shifts back to the last working day before it plus <see cref="WorkdayAlertConfig.ExtraWorkdayBuffer"/> working days.
    /// </summary>
    public static int EffectiveWarningThreshold(
        DateTimeOffset expirationDate,
        int baseThreshold,
        WorkdayAlertConfig config,
        TimeZoneInfo? timeZone = null,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        int safeBase = Math.Max(1, baseThreshold);
        if (!config.IsEnabled)
        {
            return safeBase;
        }

        TimeZoneInfo tz = timeZone ?? TimeZoneInfo.Local;
        DateOnly expiryStartOfDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(expirationDate, tz).DateTime);
        DateOnly baseWarningStart = expiryStartOfDay.AddDays(-safeBase);

        if (!IsNonWorkingDay(baseWarningStart, config.Region, culture))
        {
            return safeBase;
        }

        // Step 1: move back to the last working day before baseWarningStart.
        DateOnly candidate = baseWarningStart;
        int guardSteps = 0;
        while (IsNonWorkingDay(candidate, config.Region, culture) && guardSteps < 30)
        {
            candidate = candidate.AddDays(-1);
            guardSteps++;
        }

        // Step 2: move back by extraWorkdayBuffer additional working days.
        int remainingBuffer = Math.Clamp(
            config.ExtraWorkdayBuffer,
            WorkdayAlertConfig.MinExtraWorkdayBuffer,
            WorkdayAlertConfig.MaxExtraWorkdayBuffer);

        while (remainingBuffer > 0 && guardSteps < 60)
        {
            candidate = candidate.AddDays(-1);
            guardSteps++;
            if (!IsNonWorkingDay(candidate, config.Region, culture))
            {
                remainingBuffer--;
            }
        }

        int shiftedDays = expiryStartOfDay.DayNumber - candidate.DayNumber;
        return Math.Max(safeBase, shiftedDays);
    }

    private static string? TryExtractTwoLetterRegion(CultureInfo? culture)
    {
        if (culture is not null)
        {
            if (culture.Equals(CultureInfo.InvariantCulture) || string.IsNullOrWhiteSpace(culture.Name))
            {
                return null;
            }

            try
            {
                if (!culture.IsNeutralCulture)
                {
                    return new RegionInfo(culture.Name).TwoLetterISORegionName;
                }

                CultureInfo specific = CultureInfo.CreateSpecificCulture(culture.Name);
                return new RegionInfo(specific.Name).TwoLetterISORegionName;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        try
        {
            return RegionInfo.CurrentRegion.TwoLetterISORegionName;
        }
        catch (ArgumentException)
        {
            return TryExtractTwoLetterRegion(CultureInfo.CurrentCulture);
        }
    }

    private static HashSet<MonthDay> GetHolidayDates(int year, HolidayRegion region)
    {
        var result = new HashSet<MonthDay>();
        (int easterMonth, int easterDay) = EasterSunday(year);
        var easterDate = new DateOnly(year, easterMonth, easterDay);

        void AddFixed(int month, int day) => result.Add(new MonthDay(month, day));

        void AddEasterOffset(int offsetDays)
        {
            DateOnly shifted = easterDate.AddDays(offsetDays);
            if (shifted.Year == year)
            {
                result.Add(new MonthDay(shifted.Month, shifted.Day));
            }
        }

        void AddObservedUs(int month, int day)
        {
            AddFixed(month, day);
            var date = new DateOnly(year, month, day);
            if (date.DayOfWeek == DayOfWeek.Saturday)
            {
                DateOnly friday = date.AddDays(-1);
                if (friday.Year == year)
                {
                    result.Add(new MonthDay(friday.Month, friday.Day));
                }
            }
            else if (date.DayOfWeek == DayOfWeek.Sunday)
            {
                DateOnly monday = date.AddDays(1);
                if (monday.Year == year)
                {
                    result.Add(new MonthDay(monday.Month, monday.Day));
                }
            }
        }

        void AddNthWeekday(int month, DayOfWeek targetDay, int ordinal)
        {
            var firstOfMonth = new DateOnly(year, month, 1);
            int delta = ((int)targetDay - (int)firstOfMonth.DayOfWeek + 7) % 7;
            int day = 1 + delta + (ordinal - 1) * 7;
            if (day <= DateTime.DaysInMonth(year, month))
            {
                result.Add(new MonthDay(month, day));
            }
        }

        void AddLastWeekday(int month, DayOfWeek targetDay)
        {
            int lastDay = DateTime.DaysInMonth(year, month);
            var cursor = new DateOnly(year, month, lastDay);
            for (int step = 0; step < 7; step++)
            {
                if (cursor.DayOfWeek == targetDay)
                {
                    result.Add(new MonthDay(cursor.Month, cursor.Day));
                    return;
                }

                cursor = cursor.AddDays(-1);
            }
        }

        void AddUkSubstitute(int month, int day)
        {
            AddFixed(month, day);
            var date = new DateOnly(year, month, day);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                DateOnly candidate = date;
                for (int step = 0; step < 4; step++)
                {
                    candidate = candidate.AddDays(1);
                    if (candidate.Year != year)
                    {
                        break;
                    }

                    if (candidate.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                    {
                        var md = new MonthDay(candidate.Month, candidate.Day);
                        if (result.Add(md))
                        {
                            break;
                        }
                    }
                }
            }
        }

        switch (region)
        {
            case HolidayRegion.Pl:
                AddFixed(1, 1);      // New Year's Day
                AddFixed(1, 6);      // Epiphany
                AddEasterOffset(0);  // Easter Sunday
                AddEasterOffset(1);  // Easter Monday
                AddFixed(5, 1);      // Labour Day
                AddFixed(5, 3);      // Constitution Day
                AddEasterOffset(49); // Pentecost Sunday
                AddEasterOffset(60); // Corpus Christi
                AddFixed(8, 15);     // Assumption of Mary
                AddFixed(11, 1);     // All Saints' Day
                AddFixed(11, 11);    // Independence Day
                if (year >= 2025)
                {
                    AddFixed(12, 24); // Christmas Eve (public holiday in PL since 2025)
                }

                AddFixed(12, 25);    // Christmas Day
                AddFixed(12, 26);    // Second Day of Christmas
                break;

            case HolidayRegion.Us:
                AddObservedUs(1, 1);                             // New Year's Day
                AddNthWeekday(1, DayOfWeek.Monday, 3);           // MLK Jr. Day
                AddNthWeekday(2, DayOfWeek.Monday, 3);           // Presidents' Day
                AddLastWeekday(5, DayOfWeek.Monday);             // Memorial Day
                AddObservedUs(6, 19);                            // Juneteenth
                AddObservedUs(7, 4);                             // Independence Day
                AddNthWeekday(9, DayOfWeek.Monday, 1);           // Labor Day
                AddNthWeekday(10, DayOfWeek.Monday, 2);          // Columbus Day
                AddObservedUs(11, 11);                           // Veterans Day
                AddNthWeekday(11, DayOfWeek.Thursday, 4);        // Thanksgiving
                AddObservedUs(12, 25);                           // Christmas Day
                break;

            case HolidayRegion.Gb:
                AddUkSubstitute(1, 1);                           // New Year's Day
                AddEasterOffset(-2);                             // Good Friday
                AddEasterOffset(1);                              // Easter Monday
                AddNthWeekday(5, DayOfWeek.Monday, 1);           // Early May Bank Holiday
                AddLastWeekday(5, DayOfWeek.Monday);             // Spring Bank Holiday
                AddLastWeekday(8, DayOfWeek.Monday);             // Summer Bank Holiday
                AddUkSubstitute(12, 25);                         // Christmas Day
                AddUkSubstitute(12, 26);                         // Boxing Day
                break;

            case HolidayRegion.De:
                AddFixed(1, 1);      // Neujahr
                AddEasterOffset(-2); // Karfreitag
                AddEasterOffset(1);  // Ostermontag
                AddFixed(5, 1);      // Tag der Arbeit
                AddEasterOffset(39); // Christi Himmelfahrt
                AddEasterOffset(50); // Pfingstmontag
                AddFixed(10, 3);     // Tag der Deutschen Einheit
                AddFixed(12, 25);    // 1. Weihnachtstag
                AddFixed(12, 26);    // 2. Weihnachtstag
                break;

            case HolidayRegion.Cz:
                AddFixed(1, 1);      // Nový rok
                AddEasterOffset(-2); // Velký pátek
                AddEasterOffset(1);  // Velikonoční pondělí
                AddFixed(5, 1);      // Svátek práce
                AddFixed(5, 8);      // Den vítězství
                AddFixed(7, 5);      // Cyril a Metoděj
                AddFixed(7, 6);      // Jan Hus
                AddFixed(9, 28);     // Den české státnosti
                AddFixed(10, 28);    // Vznik samostatného československého státu
                AddFixed(11, 17);    // Den boje za svobodu a demokracii
                AddFixed(12, 24);    // Štědrý den
                AddFixed(12, 25);    // 1. svátek vánoční
                AddFixed(12, 26);    // 2. svátek vánoční
                break;

            case HolidayRegion.Sk:
                AddFixed(1, 1);      // Deň vzniku SR
                AddFixed(1, 6);      // Zjavenie Pána
                AddEasterOffset(-2); // Veľký piatok
                AddEasterOffset(1);  // Veľkonočný pondelok
                AddFixed(5, 1);      // Sviatok práce
                AddFixed(5, 8);      // Deň víťazstva nad fašizmom
                AddFixed(7, 5);      // Sviatok sv. Cyrila a Metoda
                AddFixed(8, 29);     // Výročie SNP
                AddFixed(9, 15);     // Sedembolestná Panna Mária
                AddFixed(11, 1);     // Sviatok Všetkých svätých
                AddFixed(11, 17);    // Deň boja za slobodu a demokraciu
                AddFixed(12, 24);    // Štedrý deň
                AddFixed(12, 25);    // Prvý sviatok vianočný
                AddFixed(12, 26);    // Druhý sviatok vianočný
                break;

            case HolidayRegion.Hu:
                AddFixed(1, 1);      // Újév
                AddFixed(3, 15);     // 1848-as forradalom
                AddEasterOffset(-2); // Nagypéntek
                AddEasterOffset(1);  // Húsvéthétfő
                AddFixed(5, 1);      // A munka ünnepe
                AddEasterOffset(50); // Pünkösdhétfő
                AddFixed(8, 20);     // Államalapítás ünnepe
                AddFixed(10, 23);    // 1956-os forradalom
                AddFixed(11, 1);     // Mindenszentek
                AddFixed(12, 25);    // Karácsony
                AddFixed(12, 26);    // Karácsony másnapja
                break;

            case HolidayRegion.Auto:
            case HolidayRegion.WeekendsOnly:
                break;
        }

        return result;
    }
}

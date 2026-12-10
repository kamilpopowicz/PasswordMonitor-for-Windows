namespace PasswordMonitor.Windows.Core.Domain;

public readonly record struct FileTimeConversionResult(
    DateTimeOffset? UtcDateTime,
    PasswordAccountFlag AccountFlag);

public static class WindowsFileTimeConverter
{
    public const long NeverExpiresSentinel = long.MaxValue;
    public const int DontExpirePasswordFlag = 0x10000;

    public static FileTimeConversionResult ConvertPwdLastSet(long pwdLastSet, int userAccountControl = 0)
    {
        if ((userAccountControl & DontExpirePasswordFlag) != 0)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }

        if (pwdLastSet == 0)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.MustChangeAtNextLogon);
        }

        if (pwdLastSet < 0 || pwdLastSet == NeverExpiresSentinel)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }

        try
        {
            DateTimeOffset utc = DateTimeOffset.FromFileTime(pwdLastSet).ToUniversalTime();
            return new FileTimeConversionResult(utc, PasswordAccountFlag.Normal);
        }
        catch (ArgumentOutOfRangeException)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }
    }

    public static FileTimeConversionResult ConvertComputedExpiry(long computedExpiryFileTime, int userAccountControl = 0)
    {
        if ((userAccountControl & DontExpirePasswordFlag) != 0)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }

        if (computedExpiryFileTime == 0)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.MustChangeAtNextLogon);
        }

        if (computedExpiryFileTime < 0 || computedExpiryFileTime == NeverExpiresSentinel)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }

        try
        {
            DateTimeOffset utc = DateTimeOffset.FromFileTime(computedExpiryFileTime).ToUniversalTime();
            return new FileTimeConversionResult(utc, PasswordAccountFlag.Normal);
        }
        catch (ArgumentOutOfRangeException)
        {
            return new FileTimeConversionResult(null, PasswordAccountFlag.NeverExpires);
        }
    }
}

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PasswordMonitor.Windows.Platform.Power;

/// <summary>
/// Listens for Windows system resume (WM_POWERBROADCAST) and session unlock (WM_WTSSESSION_CHANGE)
/// on a dedicated message-only window without requiring administrator rights.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class SessionAndPowerMonitor : IDisposable
{
    private const uint WmPowerBroadcast = 0x0218;
    private const uint WmWtsSessionChange = 0x02B1;
    private const nuint PbtApmResumeAutomatic = 0x0012;
    private const nuint PbtApmResumeSuspend = 0x0007;
    private const nuint WtsSessionUnlock = 0x0008;
    private const uint NotifyForThisSession = 0;

    private readonly Action _onWakeOrUnlock;
    private readonly WndProcDelegate _wndProc;
    private readonly string _className;
    private nint _hWnd;
    private bool _wtsRegistered;
    private bool _disposed;

    public SessionAndPowerMonitor(Action onWakeOrUnlock)
    {
        _onWakeOrUnlock = onWakeOrUnlock ?? throw new ArgumentNullException(nameof(onWakeOrUnlock));
        _wndProc = WindowProc;
        _className = $"PasswordMonitorPowerMsgWnd_{Guid.NewGuid():N}";
    }

    public void Start()
    {
        if (_disposed || _hWnd != nint.Zero)
        {
            return;
        }

        nint hInstance = GetModuleHandleW(null);
        var wndClass = new WndClassEx
        {
            cbSize = (uint)Marshal.SizeOf<WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = hInstance,
            lpszClassName = _className
        };

        _ = RegisterClassExW(ref wndClass);
        _hWnd = CreateWindowExW(0, _className, "PasswordMonitorPowerHost", 0, 0, 0, 0, 0, new nint(-3), nint.Zero, hInstance, nint.Zero);
        if (_hWnd != nint.Zero)
        {
            _wtsRegistered = WTSRegisterSessionNotification(_hWnd, NotifyForThisSession);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_hWnd != nint.Zero)
        {
            if (_wtsRegistered)
            {
                _ = WTSUnRegisterSessionNotification(_hWnd);
                _wtsRegistered = false;
            }

            _ = DestroyWindow(_hWnd);
            _hWnd = nint.Zero;
        }
    }

    private nint WindowProc(nint hWnd, uint msg, nuint wParam, nint lParam)
    {
        if (msg == WmPowerBroadcast && (wParam == PbtApmResumeAutomatic || wParam == PbtApmResumeSuspend))
        {
            _onWakeOrUnlock();
        }
        else if (msg == WmWtsSessionChange && wParam == WtsSessionUnlock)
        {
            _onWakeOrUnlock();
        }

        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    private delegate nint WndProcDelegate(nint hWnd, uint msg, nuint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WndClassEx
    {
        public uint cbSize;
        public uint style;
        public nint lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        public string? lpszMenuName;
        public string? lpszClassName;
        public nint hIconSm;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern ushort RegisterClassExW(ref WndClassEx lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight, nint hWndParent, nint hMenu, nint hInstance, nint lpParam);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DestroyWindow(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint DefWindowProcW(nint hWnd, uint msg, nuint wParam, nint lParam);

    [DllImport("wtsapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool WTSRegisterSessionNotification(nint hWnd, uint dwFlags);

    [DllImport("wtsapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool WTSUnRegisterSessionNotification(nint hWnd);
}

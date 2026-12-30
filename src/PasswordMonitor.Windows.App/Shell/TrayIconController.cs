using System.Runtime.InteropServices;
using PasswordMonitor.Windows.App.Services;

namespace PasswordMonitor.Windows.App.Shell;

public sealed record TrayMenuCallbacks(
    Action ToggleMainWindow,
    Action OpenMainWindow,
    Action CheckNow,
    Action OpenPasswordChange,
    Action OpenSettings,
    Action OpenLogs,
    Action OpenHelp,
    Action OpenAbout,
    Action QuitApp);

/// <summary>
/// Isolated Win32 notification-area (system tray) icon adapter backed by a dedicated message-only window.
/// Also delivers native Windows system notifications (toast / Notification Center) for unpackaged builds.
/// </summary>
public sealed class TrayIconController : IDisposable
{
    private const uint WmUser = 0x0400;
    private const uint WmTrayCallback = WmUser + 42;
    private const uint WmLButtonUp = 0x0202;
    private const uint WmRButtonUp = 0x0205;
    private const uint WmCommand = 0x0111;
    private const uint NinBalloonUserClick = WmUser + 5;

    private const uint NimAdd = 0x00000000;
    private const uint NimModify = 0x00000001;
    private const uint NimDelete = 0x00000002;
    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;
    private const uint NifInfo = 0x00000010;

    private const uint NiifInfo = 0x00000001;
    private const uint NiifWarning = 0x00000002;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x0010;
    private const uint LrDefaultSize = 0x0040;

    private const uint MfString = 0x00000000;
    private const uint MfSeparator = 0x00000800;
    private const uint TpmRightButton = 0x0002;
    private const uint TpmReturnCmd = 0x0100;

    private const uint CmdOpen = 1001;
    private const uint CmdCheckNow = 1002;
    private const uint CmdChangePassword = 1003;
    private const uint CmdSettings = 1004;
    private const uint CmdLogs = 1005;
    private const uint CmdAbout = 1006;
    private const uint CmdHelp = 1007;
    private const uint CmdQuit = 1099;

    private readonly LocalizationService _localization;
    private readonly TrayMenuCallbacks _callbacks;
    private readonly WndProcDelegate _wndProc;
    private readonly string _className;
    private nint _messageWindowHandle;
    private nint _customIconHandle;
    private bool _iconAdded;
    private bool _disposed;

    public bool AdvancedModeEnabled { get; set; }

    public TrayIconController(LocalizationService localization, TrayMenuCallbacks callbacks)
    {
        _localization = localization;
        _callbacks = callbacks;
        _wndProc = WindowProc;
        _className = $"PasswordMonitorTrayMsgWnd_{Guid.NewGuid():N}";
    }

    public void Initialize(string initialTooltip)
    {
        if (_disposed || _iconAdded)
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
        _messageWindowHandle = CreateWindowExW(
            0, _className, "PasswordMonitorTrayHost", 0, 0, 0, 0, 0,
            new nint(-3), nint.Zero, hInstance, nint.Zero);

        if (_messageWindowHandle == nint.Zero)
        {
            return;
        }

        NotifyIconData data = CreateIconData(initialTooltip);
        _iconAdded = Shell_NotifyIconW(NimAdd, ref data);
    }

    public void UpdateTooltip(string tooltip)
    {
        if (!_iconAdded || _disposed || _messageWindowHandle == nint.Zero)
        {
            return;
        }

        NotifyIconData data = CreateIconData(tooltip);
        _ = Shell_NotifyIconW(NimModify, ref data);
    }

    public bool ShowSystemNotification(string title, string message, bool isWarning = true)
    {
        if (!_iconAdded || _disposed || _messageWindowHandle == nint.Zero)
        {
            return false;
        }

        string safeTitle = title.Length > 63 ? title[..63] : title;
        string safeMessage = message.Length > 255 ? message[..255] : message;

        var data = new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _messageWindowHandle,
            uID = 1,
            uFlags = NifInfo,
            szTip = string.Empty,
            szInfoTitle = safeTitle,
            szInfo = safeMessage,
            dwInfoFlags = isWarning ? NiifWarning : NiifInfo
        };

        return Shell_NotifyIconW(NimModify, ref data);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_iconAdded && _messageWindowHandle != nint.Zero)
        {
            NotifyIconData data = CreateIconData(string.Empty);
            _ = Shell_NotifyIconW(NimDelete, ref data);
            _iconAdded = false;
        }

        if (_messageWindowHandle != nint.Zero)
        {
            _ = DestroyWindow(_messageWindowHandle);
            _messageWindowHandle = nint.Zero;
        }

        if (_customIconHandle != nint.Zero)
        {
            _ = DestroyIcon(_customIconHandle);
            _customIconHandle = nint.Zero;
        }
    }

    private nint ResolveTrayIconHandle()
    {
        if (_customIconHandle != nint.Zero)
        {
            return _customIconHandle;
        }

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            nint loaded = LoadImageW(nint.Zero, iconPath, ImageIcon, 0, 0, LrLoadFromFile | LrDefaultSize);
            if (loaded != nint.Zero)
            {
                _customIconHandle = loaded;
                return _customIconHandle;
            }
        }

        return LoadIconW(nint.Zero, new nint(32512));
    }

    private NotifyIconData CreateIconData(string tooltip)
    {
        string truncated = tooltip.Length > 127 ? tooltip[..127] : tooltip;
        return new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
            hWnd = _messageWindowHandle,
            uID = 1,
            uFlags = NifMessage | NifIcon | NifTip,
            uCallbackMessage = WmTrayCallback,
            hIcon = ResolveTrayIconHandle(),
            szTip = truncated,
            szInfo = string.Empty,
            szInfoTitle = string.Empty
        };
    }

    private nint WindowProc(nint hWnd, uint msg, nuint wParam, nint lParam)
    {
        if (msg == WmTrayCallback)
        {
            uint mouseEvent = (uint)(lParam.ToInt64() & 0xFFFF);
            if (mouseEvent == WmLButtonUp)
            {
                _callbacks.ToggleMainWindow();
                return nint.Zero;
            }

            if (mouseEvent == NinBalloonUserClick)
            {
                _callbacks.OpenMainWindow();
                return nint.Zero;
            }

            if (mouseEvent == WmRButtonUp)
            {
                ShowContextMenu();
                return nint.Zero;
            }
        }
        else if (msg == WmCommand)
        {
            HandleMenuCommand((uint)(wParam.ToUInt64() & 0xFFFF));
            return nint.Zero;
        }

        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        nint menu = CreatePopupMenu();
        if (menu == nint.Zero)
        {
            return;
        }

        try
        {
            _ = AppendMenuW(menu, MfString, CmdOpen, _localization.GetString("ActionOpenStatus"));
            _ = AppendMenuW(menu, MfString, CmdCheckNow, _localization.GetString("ActionCheckNow"));
            _ = AppendMenuW(menu, MfString, CmdChangePassword, _localization.GetString("ActionChangePassword"));
            _ = AppendMenuW(menu, MfSeparator, 0, null);
            _ = AppendMenuW(menu, MfString, CmdSettings, _localization.GetString("ActionSettings"));
            if (AdvancedModeEnabled)
            {
                _ = AppendMenuW(menu, MfString, CmdLogs, _localization.GetString("ActionLogs"));
            }

            _ = AppendMenuW(menu, MfString, CmdHelp, _localization.GetString("ActionHelp"));
            _ = AppendMenuW(menu, MfString, CmdAbout, _localization.GetString("ActionAbout"));
            _ = AppendMenuW(menu, MfSeparator, 0, null);
            _ = AppendMenuW(menu, MfString, CmdQuit, _localization.GetString("ActionQuit"));

            _ = GetCursorPos(out Point pt);
            _ = SetForegroundWindow(_messageWindowHandle);
            uint cmd = TrackPopupMenu(menu, TpmRightButton | TpmReturnCmd, pt.X, pt.Y, 0, _messageWindowHandle, nint.Zero);
            _ = PostMessageW(_messageWindowHandle, 0, nint.Zero, nint.Zero);
            if (cmd != 0)
            {
                HandleMenuCommand(cmd);
            }
        }
        finally
        {
            _ = DestroyMenu(menu);
        }
    }

    private void HandleMenuCommand(uint cmd)
    {
        switch (cmd)
        {
            case CmdOpen: _callbacks.OpenMainWindow(); break;
            case CmdCheckNow: _callbacks.CheckNow(); break;
            case CmdChangePassword: _callbacks.OpenPasswordChange(); break;
            case CmdSettings: _callbacks.OpenSettings(); break;
            case CmdLogs: _callbacks.OpenLogs(); break;
            case CmdHelp: _callbacks.OpenHelp(); break;
            case CmdAbout: _callbacks.OpenAbout(); break;
            case CmdQuit: _callbacks.QuitApp(); break;
        }
    }

    private delegate nint WndProcDelegate(nint hWnd, uint msg, nuint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X; public int Y; }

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

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public nint hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public nint hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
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

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint LoadIconW(nint hInstance, nint lpIconName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint LoadImageW(nint hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DestroyIcon(nint hIcon);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool AppendMenuW(nint hMenu, uint uFlags, nuint uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DestroyMenu(nint hMenu);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint TrackPopupMenu(nint hMenu, uint uFlags, int x, int y, int nReserved, nint hWnd, nint prcRect);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool PostMessageW(nint hWnd, uint msg, nint wParam, nint lParam);
}

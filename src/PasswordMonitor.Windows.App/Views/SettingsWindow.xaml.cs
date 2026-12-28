using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core.Domain;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.Settings;
using Windows.System;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class SettingsWindow : Window
{
    private readonly LocalizationService _localization;
    private readonly Action<AppSettings> _onSave;
    private readonly Action _onTestNotification;
    private readonly Action _onOpenAboutUpdates;
    private readonly Action _onDeleteLocalData;
    private readonly Action<TroubleshootingDestination> _onOpenHelp;
    private readonly string _domainSummary;
    private AppSettings _workingSettings;
    private int _selectedTabIndex;
    private bool _isDeleteDialogOpen;

    public SettingsWindow(
        AppSettings initialSettings,
        string domainSummary,
        LocalizationService localization,
        Action<AppSettings> onSave,
        Action onTestNotification,
        Action onOpenAboutUpdates,
        Action onDeleteLocalData,
        Action<TroubleshootingDestination> onOpenHelp)
    {
        _workingSettings = initialSettings;
        _domainSummary = domainSummary;
        _localization = localization;
        _onSave = onSave;
        _onTestNotification = onTestNotification;
        _onOpenAboutUpdates = onOpenAboutUpdates;
        _onDeleteLocalData = onDeleteLocalData;
        _onOpenHelp = onOpenHelp;

        InitializeComponent();
        ApplyLocalizedLabels(_domainSummary);
        BindSettings(_workingSettings);
        SelectTab(0);
        WireTabShortcuts();

        EventHandler langHandler = (_, _) =>
        {
            ApplyLocalizedLabels(_domainSummary);
            BindSettings(_workingSettings);
            UpdateActiveTabHighlight();
        };
        _localization.LanguageChanged += langHandler;
        Closed += (_, _) => _localization.LanguageChanged -= langHandler;

        if (Content is FrameworkElement root)
        {
            root.ActualThemeChanged += (_, _) => UpdateActiveTabHighlight();
        }
    }

    private void ApplyLocalizedLabels(string domainSummary)
    {
        Title = _localization.GetString("SettingsTitle");
        GeneralTabLabel.Text = _localization.GetString("SettingsTabGeneral");
        NotificationsTabLabel.Text = _localization.GetString("SettingsTabNotifications");
        DirectoryTabLabel.Text = _localization.GetString("SettingsTabDirectory");
        AdvancedTabLabel.Text = _localization.GetString("SettingsTabAdvanced");
        HelpTabLabel.Text = _localization.GetString("SettingsTabHelp");

        LanguageLabel.Text = _localization.GetString("SettingsLanguageLabel");
        ThemeLabel.Text = _localization.GetString("SettingsThemeLabel");
        LaunchAtLoginCheckBox.Content = _localization.GetString("SettingsLaunchAtLogin");
        AdvancedModeToggle.Header = _localization.GetString("SettingsAdvancedModeToggle");
        AdvancedModeSubtitleText.Text = _localization.GetString("SettingsAdvancedModeSubtitle");

        LanguageComboBox.Items.Clear();
        LanguageComboBox.Items.Add("System");
        LanguageComboBox.Items.Add("English");
        LanguageComboBox.Items.Add("Polski");

        ThemeComboBox.Items.Clear();
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeAuto"));
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeLight"));
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeDark"));

        WarningThresholdLabel.Text = _localization.GetString("SettingsWarningThresholdLabel");
        WorkdayShiftToggle.Header = _localization.GetString("SettingsWorkdayShiftToggle");
        WorkdayShiftSubtitleText.Text = _localization.GetString("SettingsWorkdayShiftSubtitle");
        WorkdayOptionsExpander.Header = _localization.GetString("SettingsWorkdayCustomOptions");
        HolidayRegionLabel.Text = _localization.GetString("SettingsWorkdayRegionLabel");
        WorkdayExtraBufferLabel.Text = _localization.GetString("SettingsWorkdayExtraBufferLabel");
        WorkdayExtraBufferFootnoteText.Text = _localization.GetString("SettingsWorkdayExtraBufferFootnote");

        HolidayRegionComboBox.Items.Clear();
        foreach (HolidayRegion region in HolidayCalendarProvider.AllRegions)
        {
            HolidayRegionComboBox.Items.Add(FormatHolidayRegionDisplayName(region));
        }

        NotificationTimeLabel.Text = _localization.GetString("SettingsNotificationTimeLabel");
        QuietHoursStartLabel.Text = _localization.GetString("SettingsQuietHoursStartLabel");
        QuietHoursEndLabel.Text = _localization.GetString("SettingsQuietHoursEndLabel");
        TestNotificationButton.Content = _localization.GetString("SettingsTestNotification");

        DomainStatusText.Text = domainSummary;
        MaxAgeLabel.Text = _localization.GetString("SettingsMaxAgeLabel");

        MinimalLoggingCheckBox.Content = _localization.GetString("SettingsMinimalLogging");
        AutoUpdateChecksCheckBox.Content = _localization.GetString("SettingsAutoUpdateChecks");
        UpdateCooldownNoticeText.Text = _localization.GetString("SettingsUpdateCooldownNotice");
        CheckUpdatesButton.Content = _localization.GetString("SettingsCheckForUpdates");
        ResetDefaultsButton.Content = _localization.GetString("SettingsResetDefaults");
        DeleteLocalDataButton.Content = _localization.GetString("SettingsDeleteApp");
        HelpPanelTitle.Text = _localization.GetString("SettingsHelpHeading");
        HelpPanelDescription.Text = _localization.GetString("SettingsHelpDescription");
        OpenHelpCenterButton.Content = _localization.GetString("SettingsHelpOpenCenter");
        OpenNotificationsHelpButton.Content = _localization.GetString("SettingsHelpNotificationsGuide");
        OpenWorkdayHelpButton.Content = _localization.GetString("SettingsHelpWorkdayGuide");
        OpenLogsHelpButton.Content = _localization.GetString("SettingsHelpLogsGuide");
        SaveButton.Content = _localization.GetString("ActionSave");
    }

    private string FormatHolidayRegionDisplayName(HolidayRegion region) => region switch
    {
        HolidayRegion.Auto => FormatAutoRegionName(),
        HolidayRegion.Pl => "Polska (PL)",
        HolidayRegion.Us => "United States (US)",
        HolidayRegion.Gb => "United Kingdom (GB)",
        HolidayRegion.De => "Deutschland (DE)",
        HolidayRegion.Cz => "Česko (CZ)",
        HolidayRegion.Sk => "Slovensko (SK)",
        HolidayRegion.Hu => "Magyarország (HU)",
        HolidayRegion.WeekendsOnly => _localization.GetString("SettingsWorkdayRegionWeekendsOnly"),
        _ => _localization.GetString("SettingsWorkdayRegionWeekendsOnly")
    };

    private string FormatAutoRegionName()
    {
        HolidayRegion detected = HolidayCalendarProvider.ResolvedRegion(HolidayRegion.Auto);
        string suffix = detected == HolidayRegion.WeekendsOnly
            ? _localization.GetString("SettingsWorkdayRegionWeekendsOnly")
            : HolidayCalendarProvider.ToConfigValue(detected).ToUpperInvariant();
        return $"{_localization.GetString("SettingsWorkdayRegionAuto")} ({suffix})";
    }

    private void BindSettings(AppSettings settings)
    {
        LanguageComboBox.SelectedIndex = settings.AppLanguage.ToLowerInvariant() switch
        {
            "en-us" or "en" => 1,
            "pl-pl" or "pl" => 2,
            _ => 0
        };

        ThemeComboBox.SelectedIndex = settings.ThemeMode.ToLowerInvariant() switch
        {
            "light" => 1,
            "dark" => 2,
            _ => 0
        };

        LaunchAtLoginCheckBox.IsChecked = settings.LaunchAtLogin;
        AdvancedModeToggle.IsOn = settings.AdvancedModeEnabled;
        WarningThresholdBox.Value = settings.WarningThresholdDays;

        WorkdayShiftToggle.IsOn = settings.WorkdayShiftEnabled;
        ApplyAdvancedModeVisibility();

        HolidayRegion parsedRegion = HolidayCalendarProvider.TryParseRegion(settings.WorkdayHolidayRegion, out HolidayRegion r)
            ? r
            : WorkdayAlertConfig.DefaultRegion;
        int regionIndex = 0;
        for (int i = 0; i < HolidayCalendarProvider.AllRegions.Count; i++)
        {
            if (HolidayCalendarProvider.AllRegions[i] == parsedRegion)
            {
                regionIndex = i;
                break;
            }
        }

        HolidayRegionComboBox.SelectedIndex = regionIndex;
        WorkdayExtraBufferBox.Value = settings.WorkdayExtraBuffer;

        NotificationTimeBox.Text = settings.NotificationTime;
        QuietHoursStartBox.Text = settings.QuietHoursStart;
        QuietHoursEndBox.Text = settings.QuietHoursEnd;
        MaxAgeBox.Value = settings.MaxPasswordAgeDays;
        MinimalLoggingCheckBox.IsChecked = settings.MinimalLogging;
        AutoUpdateChecksCheckBox.IsChecked = settings.AutomaticUpdateChecks;
    }

    private bool IsTabVisible(int index) => index is not (2 or 3) || AdvancedModeToggle.IsOn;

    private void SelectTab(int index)
    {
        if (!IsTabVisible(index))
        {
            index = 0;
        }

        _selectedTabIndex = index;
        GeneralPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        NotificationsPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        DirectoryPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        AdvancedPanel.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
        HelpPanel.Visibility = index == 4 ? Visibility.Visible : Visibility.Collapsed;
        UpdateActiveTabHighlight();
    }

    private void UpdateActiveTabHighlight()
    {
        Brush? activeFill = ThemeService.ResolveThemeBrush(Content as FrameworkElement, "PMSidebarActiveFillBrush");
        Brush? activeStroke = ThemeService.ResolveThemeBrush(Content as FrameworkElement, "PMSidebarActiveStrokeBrush");
        Brush transparent = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

        Button[] tabs = [GeneralTabButton, NotificationsTabButton, DirectoryTabButton, AdvancedTabButton, HelpTabButton];
        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = i == _selectedTabIndex;
            tabs[i].Background = active && activeFill is not null ? activeFill : transparent;
            tabs[i].BorderBrush = active && activeStroke is not null ? activeStroke : transparent;
        }
    }

    private void WireTabShortcuts()
    {
        if (Content is not UIElement root)
        {
            return;
        }

        VirtualKey[] keys = [VirtualKey.Number1, VirtualKey.Number2, VirtualKey.Number3, VirtualKey.Number4, VirtualKey.Number5];
        for (int i = 0; i < keys.Length; i++)
        {
            int tabIndex = i;
            var acc = new KeyboardAccelerator { Key = keys[i], Modifiers = VirtualKeyModifiers.Control };
            acc.Invoked += (_, args) =>
            {
                args.Handled = true;
                if (!IsTabVisible(tabIndex))
                {
                    return;
                }

                SelectTab(tabIndex);
            };
            root.KeyboardAccelerators.Add(acc);
        }

        var helpShortcut = new KeyboardAccelerator { Key = VirtualKey.F1 };
        helpShortcut.Invoked += (_, args) =>
        {
            args.Handled = true;
            _onOpenHelp(TroubleshootingDestination.GeneralFaq);
        };
        root.KeyboardAccelerators.Add(helpShortcut);
    }

    private void OnGeneralTabClicked(object sender, RoutedEventArgs e) => SelectTab(0);
    private void OnNotificationsTabClicked(object sender, RoutedEventArgs e) => SelectTab(1);
    private void OnDirectoryTabClicked(object sender, RoutedEventArgs e) => SelectTab(2);
    private void OnAdvancedTabClicked(object sender, RoutedEventArgs e) => SelectTab(3);
    private void OnHelpTabClicked(object sender, RoutedEventArgs e) => SelectTab(4);

    private void OnOpenHelpCenterClicked(object sender, RoutedEventArgs e)
        => _onOpenHelp(TroubleshootingDestination.GeneralFaq);

    private void OnOpenNotificationsHelpClicked(object sender, RoutedEventArgs e)
        => _onOpenHelp(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.NotificationsSuppressedBySchedule));

    private void OnOpenWorkdayHelpClicked(object sender, RoutedEventArgs e)
        => _onOpenHelp(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.WorkdayHolidayCalendar));

    private void OnOpenLogsHelpClicked(object sender, RoutedEventArgs e)
        => _onOpenHelp(TroubleshootingDestination.ForTopic(TroubleshootingTopicId.ExportLogsForSupport));

    private void OnWorkdayShiftToggled(object sender, RoutedEventArgs e)
    {
        ApplyAdvancedModeVisibility();
    }

    private void OnAdvancedModeToggled(object sender, RoutedEventArgs e)
    {
        ApplyAdvancedModeVisibility();
    }

    private void ApplyAdvancedModeVisibility()
    {
        bool adv = AdvancedModeToggle.IsOn;
        DirectoryTabButton.Visibility = IsTabVisible(2) ? Visibility.Visible : Visibility.Collapsed;
        AdvancedTabButton.Visibility = IsTabVisible(3) ? Visibility.Visible : Visibility.Collapsed;
        AdvancedNotificationsSection.Visibility = adv ? Visibility.Visible : Visibility.Collapsed;
        WorkdayOptionsExpander.Visibility = (adv && WorkdayShiftToggle.IsOn) ? Visibility.Visible : Visibility.Collapsed;

        if (!IsTabVisible(_selectedTabIndex))
        {
            SelectTab(0);
        }
    }

    private void OnTestNotificationClicked(object sender, RoutedEventArgs e) => _onTestNotification();
    private void OnCheckUpdatesClicked(object sender, RoutedEventArgs e) => _onOpenAboutUpdates();

    private void OnResetDefaultsClicked(object sender, RoutedEventArgs e)
    {
        _workingSettings = AppSettings.Defaults;
        BindSettings(_workingSettings);
    }

    private async void OnDeleteLocalDataClicked(object sender, RoutedEventArgs e)
    {
        if (_isDeleteDialogOpen || Content is not FrameworkElement root || root.XamlRoot is null)
        {
            return;
        }

        _isDeleteDialogOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                Title = _localization.GetString("SettingsDeleteAppConfirmTitle"),
                Content = _localization.GetString("SettingsDeleteAppConfirmBody"),
                PrimaryButtonText = _localization.GetString("SettingsDeleteApp"),
                CloseButtonText = _localization.GetString("ActionCancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = root.XamlRoot
            };

            ContentDialogResult result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                _onDeleteLocalData();
            }
        }
        finally
        {
            _isDeleteDialogOpen = false;
        }
    }

    private void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        string lang = LanguageComboBox.SelectedIndex switch
        {
            1 => "en-US",
            2 => "pl-PL",
            _ => "system"
        };

        string theme = ThemeComboBox.SelectedIndex switch
        {
            1 => "light",
            2 => "dark",
            _ => "auto"
        };

        int selectedRegionIdx = HolidayRegionComboBox.SelectedIndex;
        HolidayRegion selectedRegion = selectedRegionIdx >= 0 && selectedRegionIdx < HolidayCalendarProvider.AllRegions.Count
            ? HolidayCalendarProvider.AllRegions[selectedRegionIdx]
            : WorkdayAlertConfig.DefaultRegion;

        int extraBuffer = double.IsNaN(WorkdayExtraBufferBox.Value)
            ? WorkdayAlertConfig.DefaultExtraWorkdayBuffer
            : (int)WorkdayExtraBufferBox.Value;

        var candidate = new AppSettings(
            SchemaVersion: 1,
            MaxPasswordAgeDays: double.IsNaN(MaxAgeBox.Value) ? 30 : (int)MaxAgeBox.Value,
            WarningThresholdDays: double.IsNaN(WarningThresholdBox.Value) ? 7 : (int)WarningThresholdBox.Value,
            NotificationTime: NotificationTimeBox.Text,
            QuietHoursStart: QuietHoursStartBox.Text,
            QuietHoursEnd: QuietHoursEndBox.Text,
            LaunchAtLogin: LaunchAtLoginCheckBox.IsChecked == true,
            AppLanguage: lang,
            ThemeMode: theme,
            MinimalLogging: MinimalLoggingCheckBox.IsChecked == true,
            AutomaticUpdateChecks: AutoUpdateChecksCheckBox.IsChecked == true,
            WorkdayShiftEnabled: WorkdayShiftToggle.IsOn,
            WorkdayHolidayRegion: HolidayCalendarProvider.ToConfigValue(selectedRegion),
            WorkdayExtraBuffer: extraBuffer,
            AdvancedModeEnabled: AdvancedModeToggle.IsOn);

        AppSettings validated = SettingsValidator.ValidateAndNormalize(candidate).Normalized;
        _workingSettings = validated;
        BindSettings(validated);
        _onSave(validated);
        FeedbackText.Text = _localization.GetString("SettingsSavedNotice");
    }
}

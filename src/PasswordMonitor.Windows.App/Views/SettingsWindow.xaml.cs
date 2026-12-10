using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using PasswordMonitor.Windows.App.Services;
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
    private AppSettings _workingSettings;

    public SettingsWindow(
        AppSettings initialSettings,
        string domainSummary,
        LocalizationService localization,
        Action<AppSettings> onSave,
        Action onTestNotification,
        Action onOpenAboutUpdates,
        Action onDeleteLocalData)
    {
        _workingSettings = initialSettings;
        _localization = localization;
        _onSave = onSave;
        _onTestNotification = onTestNotification;
        _onOpenAboutUpdates = onOpenAboutUpdates;
        _onDeleteLocalData = onDeleteLocalData;

        InitializeComponent();
        ApplyLocalizedLabels(domainSummary);
        BindSettings(_workingSettings);
        SelectTab(0);
        WireTabShortcuts();
    }

    private void ApplyLocalizedLabels(string domainSummary)
    {
        Title = _localization.GetString("SettingsTitle");
        GeneralTabButton.Content = _localization.GetString("SettingsTabGeneral");
        NotificationsTabButton.Content = _localization.GetString("SettingsTabNotifications");
        DirectoryTabButton.Content = _localization.GetString("SettingsTabDirectory");
        AdvancedTabButton.Content = _localization.GetString("SettingsTabAdvanced");

        LanguageLabel.Text = _localization.GetString("SettingsLanguageLabel");
        ThemeLabel.Text = _localization.GetString("SettingsThemeLabel");
        LaunchAtLoginCheckBox.Content = _localization.GetString("SettingsLaunchAtLogin");

        LanguageComboBox.Items.Clear();
        LanguageComboBox.Items.Add("System");
        LanguageComboBox.Items.Add("English");
        LanguageComboBox.Items.Add("Polski");

        ThemeComboBox.Items.Clear();
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeAuto"));
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeLight"));
        ThemeComboBox.Items.Add(_localization.GetString("SettingsThemeDark"));

        WarningThresholdLabel.Text = _localization.GetString("SettingsWarningThresholdLabel");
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
        DeleteLocalDataButton.Content = _localization.GetString("SettingsDeleteLocalData");
        SaveButton.Content = _localization.GetString("ActionSave");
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
        WarningThresholdBox.Value = settings.WarningThresholdDays;
        NotificationTimeBox.Text = settings.NotificationTime;
        QuietHoursStartBox.Text = settings.QuietHoursStart;
        QuietHoursEndBox.Text = settings.QuietHoursEnd;
        MaxAgeBox.Value = settings.MaxPasswordAgeDays;
        MinimalLoggingCheckBox.IsChecked = settings.MinimalLogging;
        AutoUpdateChecksCheckBox.IsChecked = settings.AutomaticUpdateChecks;
    }

    private void SelectTab(int index)
    {
        GeneralPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        NotificationsPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        DirectoryPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        AdvancedPanel.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void WireTabShortcuts()
    {
        if (Content is not UIElement root)
        {
            return;
        }

        VirtualKey[] keys = [VirtualKey.Number1, VirtualKey.Number2, VirtualKey.Number3, VirtualKey.Number4];
        for (int i = 0; i < keys.Length; i++)
        {
            int tabIndex = i;
            var acc = new KeyboardAccelerator { Key = keys[i], Modifiers = VirtualKeyModifiers.Control };
            acc.Invoked += (_, args) =>
            {
                args.Handled = true;
                SelectTab(tabIndex);
            };
            root.KeyboardAccelerators.Add(acc);
        }
    }

    private void OnGeneralTabClicked(object sender, RoutedEventArgs e) => SelectTab(0);
    private void OnNotificationsTabClicked(object sender, RoutedEventArgs e) => SelectTab(1);
    private void OnDirectoryTabClicked(object sender, RoutedEventArgs e) => SelectTab(2);
    private void OnAdvancedTabClicked(object sender, RoutedEventArgs e) => SelectTab(3);

    private void OnTestNotificationClicked(object sender, RoutedEventArgs e) => _onTestNotification();
    private void OnCheckUpdatesClicked(object sender, RoutedEventArgs e) => _onOpenAboutUpdates();

    private void OnResetDefaultsClicked(object sender, RoutedEventArgs e)
    {
        _workingSettings = AppSettings.Defaults;
        BindSettings(_workingSettings);
    }

    private void OnDeleteLocalDataClicked(object sender, RoutedEventArgs e) => _onDeleteLocalData();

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
            AutomaticUpdateChecks: AutoUpdateChecksCheckBox.IsChecked == true);

        AppSettings validated = SettingsValidator.ValidateAndNormalize(candidate).Normalized;
        _workingSettings = validated;
        BindSettings(validated);
        _onSave(validated);
        FeedbackText.Text = _localization.GetString("SettingsSavedNotice");
    }
}

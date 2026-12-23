using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core.Help;
using PasswordMonitor.Windows.Core.PasswordChange;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class PasswordChangeWindow : Window
{
    private readonly IPasswordChangeService _passwordChangeService;
    private readonly LocalizationService _localization;
    private readonly Func<DateTimeOffset?> _getLastPasswordSetUtc;
    private readonly Func<Task> _onSuccessRefresh;
    private readonly Action<TroubleshootingTopicId> _onOpenHelpTopic;
    private TroubleshootingTopicId? _lastHelpTopic;
    private bool _isSubmitting;
    private bool _isClosed;

    public PasswordChangeWindow(
        IPasswordChangeService passwordChangeService,
        LocalizationService localization,
        Func<DateTimeOffset?> getLastPasswordSetUtc,
        Func<Task> onSuccessRefresh,
        Action<TroubleshootingTopicId> onOpenHelpTopic)
    {
        _passwordChangeService = passwordChangeService;
        _localization = localization;
        _getLastPasswordSetUtc = getLastPasswordSetUtc;
        _onSuccessRefresh = onSuccessRefresh;
        _onOpenHelpTopic = onOpenHelpTopic;

        InitializeComponent();
        ApplyLocalizedLabels();

        EventHandler langHandler = (_, _) =>
        {
            if (!_isClosed)
            {
                ApplyLocalizedLabels();
            }
        };
        _localization.LanguageChanged += langHandler;
        Closed += (_, _) =>
        {
            _isClosed = true;
            _localization.LanguageChanged -= langHandler;
        };
    }

    private void ApplyLocalizedLabels()
    {
        Title = _localization.GetString("PasswordChangeTitle");
        CurrentPasswordLabel.Text = _localization.GetString("PasswordCurrentLabel");
        NewPasswordLabel.Text = _localization.GetString("PasswordNewLabel");
        ConfirmPasswordLabel.Text = _localization.GetString("PasswordConfirmLabel");
        AdvisoryNoteText.Text = _localization.GetString("PasswordStrengthAdvisoryNote");
        MismatchErrorText.Text = _localization.GetString("PasswordMismatchError");
        ErrorHelpButton.Content = _localization.GetString("ActionHelp");
        SubmitButton.Content = _localization.GetString("ActionChangePassword");
        CloseButton.Content = _localization.GetString("ActionClose");

        SuccessTitleText.Text = _localization.GetString("PasswordChangeSuccessTitle");
        NextStepsHeaderText.Text = _localization.GetString("PasswordChangeNextStepsHeader");
        Step1Text.Text = _localization.GetString("PasswordChangeStep1");
        Step2Text.Text = _localization.GetString("PasswordChangeStep2");
        Step3Text.Text = _localization.GetString("PasswordChangeStep3");
        CredentialNoteText.Text = _localization.GetString("PasswordChangeCredentialNote");
        SuccessHelpButton.Content = _localization.GetString("ActionOpenFullGuide");
        SuccessDoneButton.Content = _localization.GetString("ActionDone");

        UpdateStrengthAndValidation();
    }

    private void OnPasswordInputsChanged(object sender, RoutedEventArgs e)
    {
        UpdateStrengthAndValidation();
    }

    private void UpdateStrengthAndValidation()
    {
        string current = CurrentPasswordBox.Password;
        string next = NewPasswordBox.Password;
        string confirm = ConfirmPasswordBox.Password;

        if (next.Length == 0)
        {
            StrengthSection.Visibility = Visibility.Collapsed;
        }
        else
        {
            StrengthSection.Visibility = Visibility.Visible;
            PasswordStrengthAssessment assessment = PasswordStrengthAnalyzer.Evaluate(next, current);
            StrengthProgressBar.Value = assessment.Score;
            StrengthLabel.Text = assessment.Level switch
            {
                PasswordStrengthLevel.Strong => _localization.GetString("PasswordStrengthStrong"),
                PasswordStrengthLevel.Fair => _localization.GetString("PasswordStrengthFair"),
                PasswordStrengthLevel.Weak => _localization.GetString("PasswordStrengthWeak"),
                _ => _localization.GetString("PasswordStrengthVeryWeak")
            };
        }

        bool mismatch = confirm.Length > 0 && !string.Equals(next, confirm, StringComparison.Ordinal);
        MismatchErrorText.Visibility = mismatch ? Visibility.Visible : Visibility.Collapsed;

        SubmitButton.IsEnabled = !_isSubmitting
            && current.Length > 0
            && next.Length > 0
            && confirm.Length > 0
            && !mismatch;
    }

    private async void OnSubmitClicked(object sender, RoutedEventArgs e)
    {
        if (_isSubmitting)
        {
            return;
        }

        _isSubmitting = true;
        ErrorBanner.Visibility = Visibility.Collapsed;
        UpdateStrengthAndValidation();

        char[] currentChars = CurrentPasswordBox.Password.ToCharArray();
        char[] newChars = NewPasswordBox.Password.ToCharArray();

        try
        {
            PasswordChangeResult result = await _passwordChangeService
                .ChangeDomainPasswordAsync(currentChars, newChars, _getLastPasswordSetUtc())
                .ConfigureAwait(true);

            if (_isClosed)
            {
                return;
            }

            _lastHelpTopic = TroubleshootingClassifier.TopicForPasswordChange(result.Outcome);
            if (result.Succeeded)
            {
                CurrentPasswordBox.Password = string.Empty;
                NewPasswordBox.Password = string.Empty;
                ConfirmPasswordBox.Password = string.Empty;

                FormPanel.Visibility = Visibility.Collapsed;
                SuccessPanel.Visibility = Visibility.Visible;
                MainScrollViewer.ChangeView(null, 0, null);

                await _onSuccessRefresh().ConfigureAwait(true);
            }
            else
            {
                ErrorBannerText.Text = MapFailureCopy(result.Outcome);
                ErrorBanner.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            Array.Clear(currentChars, 0, currentChars.Length);
            Array.Clear(newChars, 0, newChars.Length);
            _isSubmitting = false;
            if (!_isClosed)
            {
                UpdateStrengthAndValidation();
            }
        }
    }

    private string MapFailureCopy(PasswordChangeOutcome outcome) => outcome switch
    {
        PasswordChangeOutcome.InvalidCurrentPassword => _localization.GetString("PasswordChangeInvalidCurrent"),
        PasswordChangeOutcome.PolicyChangeTooSoon => _localization.GetString("PasswordChangeTooSoon"),
        PasswordChangeOutcome.DomainUnavailable => _localization.GetString("PasswordChangeDomainUnavailable"),
        PasswordChangeOutcome.AccountLockedOrDisabled => _localization.GetString("PasswordChangeAccountLocked"),
        PasswordChangeOutcome.NotAuthorized => _localization.GetString("PasswordChangeNotAuthorized"),
        _ => _localization.GetString("PasswordChangePolicyRejected")
    };

    private void OnContextualHelpClicked(object sender, RoutedEventArgs e)
    {
        if (_lastHelpTopic.HasValue)
        {
            _onOpenHelpTopic(_lastHelpTopic.Value);
        }
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

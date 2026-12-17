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
    }

    private void ApplyLocalizedLabels()
    {
        Title = _localization.GetString("PasswordChangeTitle");
        CurrentPasswordLabel.Text = _localization.GetString("PasswordCurrentLabel");
        NewPasswordLabel.Text = _localization.GetString("PasswordNewLabel");
        ConfirmPasswordLabel.Text = _localization.GetString("PasswordConfirmLabel");
        AdvisoryNoteText.Text = _localization.GetString("PasswordStrengthAdvisoryNote");
        MismatchErrorText.Text = _localization.GetString("PasswordMismatchError");
        PostChangeGuidanceText.Text = _localization.GetString("PostChangeGuidanceBody");
        ContextualHelpButton.Content = _localization.GetString("ActionHelp");
        SubmitButton.Content = _localization.GetString("ActionChangePassword");
        CloseButton.Content = _localization.GetString("ActionClose");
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

        PasswordStrengthAssessment assessment = PasswordStrengthAnalyzer.Evaluate(next, current);
        StrengthProgressBar.Value = assessment.Score;
        StrengthLabel.Text = assessment.Level switch
        {
            PasswordStrengthLevel.Strong => _localization.GetString("PasswordStrengthStrong"),
            PasswordStrengthLevel.Fair => _localization.GetString("PasswordStrengthFair"),
            PasswordStrengthLevel.Weak => _localization.GetString("PasswordStrengthWeak"),
            _ => _localization.GetString("PasswordStrengthVeryWeak")
        };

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
        UpdateStrengthAndValidation();

        char[] currentChars = CurrentPasswordBox.Password.ToCharArray();
        char[] newChars = NewPasswordBox.Password.ToCharArray();

        try
        {
            PasswordChangeResult result = await _passwordChangeService
                .ChangeDomainPasswordAsync(currentChars, newChars, _getLastPasswordSetUtc())
                .ConfigureAwait(true);

            ResultBanner.Visibility = Visibility.Visible;
            _lastHelpTopic = TroubleshootingClassifier.TopicForPasswordChange(result.Outcome);
            ContextualHelpButton.Visibility = Visibility.Visible;
            if (result.Succeeded)
            {
                CurrentPasswordBox.Password = string.Empty;
                NewPasswordBox.Password = string.Empty;
                ConfirmPasswordBox.Password = string.Empty;
                ResultBannerText.Text = _localization.GetString("PasswordChangeSuccessBanner");
                PostChangeGuidanceText.Visibility = Visibility.Visible;
                await _onSuccessRefresh().ConfigureAwait(true);
            }
            else
            {
                PostChangeGuidanceText.Visibility = Visibility.Collapsed;
                ResultBannerText.Text = MapFailureCopy(result.Outcome);
            }
        }
        finally
        {
            Array.Clear(currentChars, 0, currentChars.Length);
            Array.Clear(newChars, 0, newChars.Length);
            _isSubmitting = false;
            UpdateStrengthAndValidation();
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

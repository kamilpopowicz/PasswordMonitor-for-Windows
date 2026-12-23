using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PasswordMonitor.Windows.App.Services;
using PasswordMonitor.Windows.Core.Help;
using Windows.ApplicationModel.DataTransfer;

namespace PasswordMonitor.Windows.App.Views;

public sealed partial class HelpCenterWindow : Window
{
    private readonly LocalizationService _localization;
    private readonly HelpRouter _helpRouter;
    private readonly HelpQuickActionHandlers _actionHandlers;
    private TroubleshootingCategory? _selectedCategory;
    private TroubleshootingTopicId? _highlightedTopic;

    public HelpCenterWindow(
        LocalizationService localization,
        HelpRouter helpRouter,
        HelpQuickActionHandlers actionHandlers)
    {
        _localization = localization;
        _helpRouter = helpRouter;
        _actionHandlers = actionHandlers;

        InitializeComponent();
        ApplyLocalizedChrome();
        BuildCategoryButtons();
        NavigateTo(_helpRouter.SelectedTopic.HasValue
            ? TroubleshootingDestination.ForTopic(_helpRouter.SelectedTopic.Value)
            : TroubleshootingDestination.GeneralFaq);

        EventHandler langHandler = (_, _) =>
        {
            ApplyLocalizedChrome();
            BuildCategoryButtons();
            RenderArticles();
        };
        _localization.LanguageChanged += langHandler;
        Closed += (_, _) => _localization.LanguageChanged -= langHandler;
    }

    public void NavigateTo(TroubleshootingDestination destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        _highlightedTopic = destination.Topic;
        _selectedCategory = null;
        SearchBox.Text = string.Empty;
        ClearSearchButton.Visibility = Visibility.Collapsed;
        RenderArticles();
    }

    private void ApplyLocalizedChrome()
    {
        Title = _localization.GetString("HelpWindowTitle");
        HeaderTitleText.Text = _localization.GetString("HelpHeaderTitle");
        HeaderSubtitleText.Text = _localization.GetString("HelpHeaderSubtitle");
        SearchBox.PlaceholderText = _localization.GetString("HelpSearchPlaceholder");
        ClearSearchButton.Content = _localization.GetString("LogsActionClear");
    }

    private void BuildCategoryButtons()
    {
        CategoryButtonsPanel.Children.Clear();

        var allBtn = new Button { Content = _localization.GetString("HelpCategoryAll") };
        allBtn.Click += (_, _) =>
        {
            _selectedCategory = null;
            RenderArticles();
        };
        CategoryButtonsPanel.Children.Add(allBtn);

        foreach (TroubleshootingCategory category in FaqCatalog.AllCategories)
        {
            TroubleshootingCategory captured = category;
            var btn = new Button { Content = _localization.GetString(CategoryTitleKey(captured)) };
            btn.Click += (_, _) =>
            {
                _selectedCategory = _selectedCategory == captured ? null : captured;
                RenderArticles();
            };
            CategoryButtonsPanel.Children.Add(btn);
        }
    }

    private void RenderArticles()
    {
        ArticlesPanel.Children.Clear();

        IReadOnlyList<FaqArticle> items = FaqCatalog.Filter(
            _selectedCategory,
            SearchBox.Text,
            _localization.GetString);

        if (items.Count == 0)
        {
            ArticlesPanel.Children.Add(new TextBlock
            {
                Text = _localization.GetString("HelpNoResults"),
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        // Bring highlighted topic to the top when navigated contextually.
        List<FaqArticle> ordered = _highlightedTopic.HasValue
            ? items.OrderByDescending(a => a.Topic == _highlightedTopic.Value).ToList()
            : items.ToList();

        foreach (FaqArticle article in ordered)
        {
            ArticlesPanel.Children.Add(BuildArticleExpander(article));
        }
    }

    private Expander BuildArticleExpander(FaqArticle article)
    {
        bool isHighlighted = _highlightedTopic == article.Topic;
        string title = _localization.GetString(article.TitleKey);
        string headerText = isHighlighted
            ? $"[{_localization.GetString("HelpFocusedBanner")}] {title}"
            : title;

        var bodyStack = new StackPanel { Spacing = 8 };
        bodyStack.Children.Add(new TextBlock
        {
            Text = _localization.GetString(article.SummaryKey),
            TextWrapping = TextWrapping.Wrap
        });

        bodyStack.Children.Add(new TextBlock
        {
            Text = $"{_localization.GetString("HelpCauseHeading")}: {_localization.GetString(article.CauseKey)}",
            TextWrapping = TextWrapping.Wrap
        });

        bodyStack.Children.Add(new TextBlock
        {
            Text = _localization.GetString("HelpStepsHeading"),
            TextWrapping = TextWrapping.Wrap
        });

        for (int i = 0; i < article.StepKeys.Count; i++)
        {
            bodyStack.Children.Add(new TextBlock
            {
                Text = $"{i + 1}. {_localization.GetString(article.StepKeys[i])}",
                TextWrapping = TextWrapping.Wrap
            });
        }

        if (article.CommandSnippet is FaqCommandSnippet snippet)
        {
            var cmdStack = new StackPanel { Spacing = 6 };
            cmdStack.Children.Add(new TextBlock
            {
                Text = _localization.GetString(snippet.ExplanationKey),
                TextWrapping = TextWrapping.Wrap
            });

            var cmdBox = new TextBox
            {
                Text = snippet.Command,
                IsReadOnly = true
            };
            cmdStack.Children.Add(cmdBox);

            var copyBtn = new Button { Content = _localization.GetString("HelpCopyCommand") };
            copyBtn.Click += (_, _) =>
            {
                var pkg = new DataPackage();
                pkg.SetText(snippet.Command);
                Clipboard.SetContent(pkg);
                copyBtn.Content = _localization.GetString("HelpCommandCopied");
            };
            cmdStack.Children.Add(copyBtn);

            cmdStack.Children.Add(new TextBlock
            {
                Text = $"{_localization.GetString(snippet.SafetyNoteKey)} {_localization.GetString(snippet.FollowUpKey)}",
                TextWrapping = TextWrapping.Wrap
            });

            bodyStack.Children.Add(cmdStack);
        }

        if (article.QuickActions.Count > 0)
        {
            var actionsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8
            };
            foreach (FaqQuickActionKind kind in article.QuickActions)
            {
                FaqQuickActionKind captured = kind;
                var actionBtn = new Button { Content = _localization.GetString(QuickActionTitleKey(captured)) };
                actionBtn.Click += (_, _) => HelpRouter.ExecuteQuickAction(captured, _actionHandlers);
                actionsRow.Children.Add(actionBtn);
            }

            bodyStack.Children.Add(actionsRow);
        }

        return new Expander
        {
            Header = headerText,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            IsExpanded = isHighlighted,
            Content = bodyStack
        };
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ClearSearchButton.Visibility = string.IsNullOrWhiteSpace(SearchBox.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;
        RenderArticles();
    }

    private void OnClearSearchClicked(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        ClearSearchButton.Visibility = Visibility.Collapsed;
        RenderArticles();
    }

    private static string CategoryTitleKey(TroubleshootingCategory category) => category switch
    {
        TroubleshootingCategory.Connectivity => "HelpCategoryConnectivity",
        TroubleshootingCategory.PasswordChange => "HelpCategoryPasswordChange",
        TroubleshootingCategory.Notifications => "HelpCategoryNotifications",
        TroubleshootingCategory.Updates => "HelpCategoryUpdates",
        _ => "HelpCategoryGeneral"
    };

    private static string QuickActionTitleKey(FaqQuickActionKind kind) => kind switch
    {
        FaqQuickActionKind.OpenWindowsNotificationSettings => "HelpActionOpenWindowsNotifications",
        FaqQuickActionKind.OpenWindowsSignInSettings => "HelpActionOpenWindowsSignIn",
        FaqQuickActionKind.OpenWindowsStartupSettings => "HelpActionOpenWindowsStartup",
        FaqQuickActionKind.OpenAppSettings => "HelpActionOpenAppSettings",
        FaqQuickActionKind.OpenLogs => "HelpActionOpenLogs",
        _ => "HelpActionCheckNow"
    };
}

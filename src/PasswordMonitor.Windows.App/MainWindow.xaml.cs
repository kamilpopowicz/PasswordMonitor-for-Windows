using System.Reflection;
using Microsoft.UI.Xaml;
using PasswordMonitor.Windows.Core;

namespace PasswordMonitor.Windows.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        string version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.0.1";
        TitleText.Text = AppMetadata.ProductName;
        VersionText.Text = version;
    }
}

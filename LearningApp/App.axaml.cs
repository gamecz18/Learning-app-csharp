using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LearningApp.ViewModels;
using LearningApp.Views;

namespace LearningApp;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var shell = new MainWindowViewModel();
            desktop.MainWindow = new MainWindow { DataContext = shell };
            desktop.Exit += (_, _) => shell.SaveAll();
        }

        base.OnFrameworkInitializationCompleted();
    }
}

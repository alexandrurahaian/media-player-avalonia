using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Platform;
using Avalonia.Styling;
using Media_Player.ViewModels;
using Media_Player.Views;
namespace Media_Player;

public partial class App : Application
{

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public void SwitchTheme()
    {
        MainWindow? mw = GetMainWindow();
        string? theme = MainWindow.fetched_settings?.theme ?? "light";
        Uri styleUri;
        
        if (theme == "dark") styleUri = new Uri("avares://Media Player/Themes/Dark.axaml", UriKind.RelativeOrAbsolute);
        else styleUri = new Uri("avares://Media Player/Themes/Light.axaml", UriKind.RelativeOrAbsolute);

        Application.Current.Styles.RemoveAt(1);
        Application.Current.Styles.Add(new StyleInclude(styleUri) { Source = styleUri});
        
        
        mw?.SwitchPlayColor(MainWindow.fetched_settings?.theme == "light" ? "/Light/" : "/Dark/");
    }

    public MainWindow? GetMainWindow()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            return desktop.MainWindow as MainWindow;

        return null;
    }

    
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
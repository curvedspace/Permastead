using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;

using LiveChartsCore; 
using LiveChartsCore.Kernel; 
using LiveChartsCore.SkiaSharpView; 

using Permastead.Themes;
using Permastead.ViewModels;
using Permastead.Views;

using Serilog;
using Services;

namespace Permastead;

public partial class App : Application
{
    public static IThemeManager? ThemeManager;
    public override void Initialize()
    {
        // ThemeManager = new FluentThemeManager();
        // ThemeManager.Initialize(this);

        AvaloniaXamlLoader.Load(this);

        CalendarMaxDateWorkaround.Register();

        if (AppSession.ServiceMode == ServiceMode.Local)
        {
            // DatabaseExists returns true when the database exists or was just created.
            if (!DataAccess.Local.HomesteaderRepository.DatabaseExists())
            {
                Log.Logger.Error("The local SQLite database could not be found or created.");
            }
            else
            {
                MigrateLocalDatabase();
            }
        }
        else
        {
            UpgradeServerDatabase();
        }
        
        
        LiveCharts.Configure(config => 
                config 
                    // you can override the theme 
                    .AddDefaultTheme()  
            
        ); 
        
        // check for existance of config sub folders
        
    }

    /// <summary>
    /// Applies any pending schema migrations to the local database. A failed migration is
    /// rolled back and logged; the app continues on the last successfully applied version.
    /// </summary>
    private static void MigrateLocalDatabase()
    {
        try
        {
            var migrator = new DataAccess.Infrastructure.SqliteSchemaMigrator(
                DataAccess.Infrastructure.DbConnectionFactories.Local,
                DataAccess.Infrastructure.LocalSchemaMigrations.All);

            var version = migrator.Migrate();
            Log.Information("Local database schema version {Version}", version);
        }
        catch (System.Exception e)
        {
            Log.Error(e, "Local database schema migration failed");
        }
    }

    /// <summary>
    /// Adds any columns the server database is missing. A failure is logged and the app continues.
    /// </summary>
    private static void UpgradeServerDatabase()
    {
        try
        {
            DataAccess.Server.HomesteaderRepository.UpgradeSchema();
        }
        catch (System.Exception e)
        {
            Log.Error(e, "Server database schema upgrade failed");
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Line below is needed to remove Avalonia data validation.
        // Without this line you will get duplicate validations from both Avalonia and CT
        //BindingPlugins.DataValidators.RemoveAt(0);

        var mainWindowViewModel = new MainWindowViewModel();

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktopLifetime:
            {
                var mainWindow = new MainWindow()
                {
                    DataContext = mainWindowViewModel
                };

                // mainWindow.Closing += (_, _) =>
                // {
                //     mainWindowViewModel.CloseLayout();
                // };
                //
                desktopLifetime.MainWindow = mainWindow;
                //
                // desktopLifetime.Exit += (_, _) =>
                // {
                //     mainWindowViewModel.CloseLayout();
                // };

                break;
            }
            case ISingleViewApplicationLifetime singleViewLifetime:
            {
                var mainView = new MainView()
                {
                    DataContext = mainWindowViewModel
                };

                singleViewLifetime.MainView = mainView;

                break;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}

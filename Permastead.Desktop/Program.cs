using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;

using Serilog;

namespace Permastead.Desktop;

public class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        ConfigureLogging();
        RegisterGlobalExceptionHandlers();

        try
        {
            Log.Information("Starting Permastead");
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception e)
        {
            Log.Fatal(e, "Permastead terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    private static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .WithDeveloperTools()
            .LogToTrace();

    private static void ConfigureLogging()
    {
        // ~/.config/permastead/log.txt on Linux/macOS, %USERPROFILE%\.config\permastead\log.txt on Windows
        var userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var logFilename = Path.Combine(userFolder, ".config", "permastead", "log.txt");

        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(logFilename,
                rollingInterval: RollingInterval.Day,
                rollOnFileSizeLimit: true)
            .CreateLogger();
    }

    private static void RegisterGlobalExceptionHandlers()
    {
        // Exceptions that escape to the top of any thread (including async void handlers).
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                Log.Fatal(ex, "Unhandled exception (terminating: {IsTerminating})", e.IsTerminating);
            else
                Log.Fatal("Unhandled non-exception object: {Object}", e.ExceptionObject);

            if (e.IsTerminating) Log.CloseAndFlush();
        };

        // Faulted fire-and-forget Tasks whose exceptions were never observed.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "Unobserved task exception");
            e.SetObserved();
        };
    }
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ObsAssistant.Core;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Persistence;
using Serilog;

namespace ObsAssistant.WinForms;

static class Program
{
    private static readonly string appGuid = "14C57D5A-EC45-42CE-9D35-E4B6DE4A9697";
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static async Task Main()
    {
        using Mutex mutex = new(false, "Global\\" + appGuid);
        if (!mutex.WaitOne(0, false))
        {
            MessageBox.Show("Only one instance of ObsAssistant can run");
            return;
        }


        using IHost host = CreateHostBuilder().Build();

        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Log.Information("ObsAssistant {ApplicationVersion} start", "1.0.0");

        var log = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("ObsAssistant.Wif.Program");

        try
        {
            using var startupCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await host.StartAsync(startupCts.Token);

            Application.Run(host.Services.GetRequiredService<Form1>());
            log.LogInformation("ObsAssistant finished");

            using var shutdownCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await host.StopAsync(shutdownCts.Token);
        }
        catch (OperationCanceledException ex)
        {
            log.LogError(ex, "Application startup or shutdown timed out");
            MessageBox.Show("Application startup or shutdown timed out. Check the application log for details.");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Unhandled application exception");
            MessageBox.Show($"Application exception: {ex.Message}");
        }
    }
    
    private static IHostBuilder CreateHostBuilder() =>
            Host.CreateDefaultBuilder()
                // configuration
                .ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.SetBasePath(AppContext.BaseDirectory);
                    configuration.AddJsonFile("appsettings.json", optional: false);
                    configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
                })
                // logging
                .ConfigureLogging(AddSerilog())
                // dependencies
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton(TimeProvider.System);
                    services.AddObsAssistantCore(context.Configuration);
                    services.AddSingleton<IRepository, JsonRepository>();
                    services.ConfigureOptions();
                    services.AddTransient<Form1>();
                });

    private static Action<HostBuilderContext, ILoggingBuilder> AddSerilog()
    {
        return (context, logging) =>
        {
            logging.ClearProviders();

            var logFilePath = context.Configuration["Logging:FilePath"];
            if (string.IsNullOrWhiteSpace(logFilePath))
            {
                throw new InvalidOperationException("The Logging:FilePath setting is missing or empty.");
            }

            var serilogLogger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console(outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3} - {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    logFilePath,
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: null,
                    retainedFileCountLimit: null,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{SourceContext}] {Level:u3} - {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            logging.AddSerilog(serilogLogger, dispose: true);
        };
    }
    private static void ConfigureOptions(this IServiceCollection services)
    {
        // Bind the configuration sections to the options objects
        services.AddOptions<AppConfiguration>()
            .BindConfiguration("AppConfiguration")
            .Validate(options => !string.IsNullOrWhiteSpace(options.SourceDirectory),
                "The 'AppConfiguration:SourceDirectory' setting is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.OutputDirectory),
                "The 'AppConfiguration:OutputDirectory' setting is required.")
            .ValidateOnStart();

        services.AddOptions<ObsConfig>()
            .BindConfiguration("AppConfiguration:Obs")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Host),
                "The 'AppConfiguration:Obs:Host' setting is required.")
            .Validate(options => options.Port is > 0 and <= 65535,
                "The 'AppConfiguration:Obs:Port' setting must be between 1 and 65535.")
            .ValidateOnStart();

        services.AddOptions<MicrophoneConfig>()
            .BindConfiguration("AppConfiguration:Microphone")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ListenerAddress),
                "The 'AppConfiguration:Microphone:ListenerAddress' setting is required.")
            .Validate(options => options.ListenerPort is > 0 and <= 65535,
                "The 'AppConfiguration:Microphone:ListenerPort' setting must be between 1 and 65535.")
            .ValidateOnStart();
    }
}

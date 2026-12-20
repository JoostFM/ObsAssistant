using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ObsAssistant.Core;
using ObsAssistant.WinForms;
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

        await host.StartAsync();

        try
        {
            host.Start();
            Application.Run(host.Services.GetRequiredService<Form1>());
            log.LogInformation("ObsAssistant finished");
            host.StopAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            var message = $"Application exception: {ex.Message} ";
            log.LogError(ex, "{Message}", message);
            MessageBox.Show(message);
        }
    }
    
    private static IHostBuilder CreateHostBuilder() =>
            Host.CreateDefaultBuilder()
                // configuration
                .ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.SetBasePath(AppContext.BaseDirectory);
                    configuration.AddJsonFile("appsettings.json", optional: false);
                })
                // logging
                .ConfigureLogging(AddSerilog())
                // dependencies
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton(TimeProvider.System);
                    services.AddObsAssistantCore(context.Configuration);
                    //services.AddOptions<ApplicationList>()
                    //    .BindConfiguration("ApplicationList")
                    //    .Validate(options => options.Applications is not null, "The 'ApplicationList:Applications' configuration section is required.")
                    //    .ValidateOnStart();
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
}

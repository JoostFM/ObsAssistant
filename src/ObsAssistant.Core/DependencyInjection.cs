using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;

namespace ObsAssistant.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddObsAssistantCore(this IServiceCollection services, IConfiguration configuration)
    {
        // Register services
        services.AddSingleton<IObsService, ObsWebSocketService>();
        services.AddSingleton<IMicService, MicService>();
        services.AddSingleton<IPublicationService, PublicationService>(sp =>
            new PublicationService(AppDomain.CurrentDomain.BaseDirectory));

        return services;
    }
}
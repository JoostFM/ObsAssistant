using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Core.Repositories;

namespace ObsAssistant.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddObsAssistantCore(this IServiceCollection services, IConfiguration configuration)
    {
        // Register services
        services.AddSingleton<IObsService, ObsWebSocketService>();
        services.AddSingleton<IMicService, MicService>();
        services.AddSingleton<IContentRepository>(sp =>
            new ContentRepository(AppDomain.CurrentDomain.BaseDirectory));
        services.AddSingleton<IPublicationService, PublicationService>();

        return services;
    }
}
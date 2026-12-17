using FilterApp.Application.Abstractions;
using FilterApp.Application.Install;
using FilterApp.Application.Settings;
using FilterApp.Application.Uninstall;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FilterApp.Application;

public static class DependencyInjection
{
    /// <summary>The use cases. Plain classes behind DI; no mediator library (MediatR is commercial since v13).</summary>
    public static IServiceCollection AddFilterAppApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IAdminEvents, NoAdminEvents>();
        services.AddSingleton(sp => new InstallNotificationService(sp.GetRequiredService<TimeProvider>()));
        services.AddScoped<InstallApp>();
        services.AddScoped<OpenSettings>();
        services.AddScoped<SaveSettings>();
        services.AddScoped<UninstallApp>();
        services.AddScoped<ReportLeftUnsaved>();
        services.AddScoped<ApplyModeRequest>();
        return services;
    }
}

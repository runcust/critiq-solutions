using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Critiq.Analytics.Tracking;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="CritiqAnalyticsOptions"/> from the "CritiqAnalytics" section.
    /// Then add <c>@addTagHelper *, Critiq.Analytics.Tracking</c> to _ViewImports.cshtml
    /// and <c>&lt;critiq-analytics /&gt;</c> to the layout.
    /// </summary>
    public static IServiceCollection AddCritiqAnalyticsTracking(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CritiqAnalyticsOptions>(configuration.GetSection(CritiqAnalyticsOptions.SectionName));
        return services;
    }
}

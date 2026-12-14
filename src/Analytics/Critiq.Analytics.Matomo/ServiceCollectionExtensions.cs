using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Matomo;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IMatomoClient"/> and <see cref="AnalyticsSnapshotService"/> from the "Matomo" section.</summary>
    public static IServiceCollection AddMatomoReporting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MatomoOptions>()
            .Bind(configuration.GetSection(MatomoOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => o.UseSampleData || !string.IsNullOrWhiteSpace(o.TokenAuth), "Matomo:TokenAuth is required unless Matomo:UseSampleData is true.");

        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AnalyticsSnapshotService>();

        if (configuration.GetValue<bool>($"{MatomoOptions.SectionName}:{nameof(MatomoOptions.UseSampleData)}"))
        {
            services.AddSingleton<IMatomoClient, SampleMatomoClient>();
            return services;
        }

        services.AddHttpClient<IMatomoClient, MatomoClient>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptions<MatomoOptions>>().Value;
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("CritiqInsights/1.0");
        });

        return services;
    }
}

using Critiq.Shared.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Critiq.Shared;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IEmailSender"/> bound to the "Email" configuration section.</summary>
    public static IServiceCollection AddCritiqEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddTransient<IEmailSender, SmtpEmailSender>();
        return services;
    }
}

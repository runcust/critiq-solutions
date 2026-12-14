using Microsoft.AspNetCore.Identity;

namespace Critiq.Analytics.Portal.Data;

public sealed class PortalUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}

public static class Roles
{
    /// <summary>Manages users and client sites, and approves reports before they go to clients.</summary>
    public const string Admin = "Admin";

    /// <summary>Uses the dashboard and writes report drafts.</summary>
    public const string Analyst = "Analyst";

    public static readonly string[] All = [Admin, Analyst];
}

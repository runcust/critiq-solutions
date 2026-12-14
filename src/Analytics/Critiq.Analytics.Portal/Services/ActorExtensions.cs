using System.Security.Claims;
using Critiq.Analytics.Portal.Data;

namespace Critiq.Analytics.Portal.Services;

public static class ActorExtensions
{
    public static Actor ToActor(this ClaimsPrincipal user) =>
        new(user.Identity?.Name ?? "unknown", user.IsInRole(Roles.Admin));
}

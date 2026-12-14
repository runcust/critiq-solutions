using System.ComponentModel.DataAnnotations;
using Critiq.Analytics.Portal.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Admin;

/// <summary>
/// Minimal team management for Critiq staff. When the shared Critiq Identity Provider
/// (src/Identity) is live, sign-in moves there and this page can go.
/// </summary>
public sealed class UsersModel(UserManager<PortalUser> users) : PageModel
{
    public IReadOnlyList<(PortalUser User, bool IsAdmin)> Team { get; private set; } = [];

    [BindProperty]
    public NewUserInput Input { get; set; } = new();

    public sealed class NewUserInput
    {
        [Required, StringLength(100), Display(Name = "Name")]
        public string DisplayName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 12), DataType(DataType.Password), Display(Name = "Temporary password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Admin (can approve reports and manage sites and team)")]
        public bool IsAdmin { get; set; }
    }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        var user = new PortalUser { UserName = Input.Email, Email = Input.Email, EmailConfirmed = true, DisplayName = Input.DisplayName.Trim() };
        var result = await users.CreateAsync(user, Input.Password);
        if (result.Succeeded)
        {
            result = await users.AddToRolesAsync(user, Input.IsAdmin ? Roles.All : [Roles.Analyst]);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await LoadAsync();
            return Page();
        }

        TempData["Message"] = $"Added {Input.Email}. Share the temporary password with them directly.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleLockAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (string.Equals(user.UserName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "You can't disable your own account.";
            return RedirectToPage();
        }

        var locked = user.LockoutEnd > DateTimeOffset.UtcNow;
        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.MaxValue);
        TempData["Message"] = locked ? $"Re-enabled {user.Email}." : $"Disabled {user.Email}.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var all = await users.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
        var admins = (await users.GetUsersInRoleAsync(Roles.Admin)).Select(u => u.Id).ToHashSet();
        Team = all.Select(u => (u, admins.Contains(u.Id))).ToList();
    }
}

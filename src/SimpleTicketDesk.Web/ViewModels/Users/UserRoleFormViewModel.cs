using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Users;

// Admin role-edit form model; the select list is populated from AppRoles so the UI and service share one role list.
public sealed class UserRoleFormViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a role.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

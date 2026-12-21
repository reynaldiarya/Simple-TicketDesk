using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Teams;

// Create/edit team form model with DataAnnotations validation.
public sealed class TeamFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Team name is required.")]
    [StringLength(100, ErrorMessage = "Team name must not exceed 100 characters.")]
    [Display(Name = "Team name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Active team")]
    public bool IsActive { get; set; } = true;
}

using System.ComponentModel.DataAnnotations;
using SimpleTicketDesk.Application.Teams.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Categories;

// Create/edit category form model with DataAnnotations validation and selectable teams.
public sealed class CategoryFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, ErrorMessage = "Category name must not exceed 100 characters.")]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Team")]
    public int? TeamId { get; set; }

    [Display(Name = "Active category")]
    public bool IsActive { get; set; } = true;

    // Populated by the controller so the select stays usable when validation fails.
    public IReadOnlyList<TeamDto> Teams { get; set; } = Array.Empty<TeamDto>();
}

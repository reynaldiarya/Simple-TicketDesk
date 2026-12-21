using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.CannedResponses;

// Form model for creating or editing a reusable canned response.
public sealed class CannedResponseFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, ErrorMessage = "Title must not exceed 100 characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Body is required.")]
    [StringLength(4000, ErrorMessage = "Body must not exceed 4000 characters.")]
    [Display(Name = "Body")]
    public string Body { get; set; } = string.Empty;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

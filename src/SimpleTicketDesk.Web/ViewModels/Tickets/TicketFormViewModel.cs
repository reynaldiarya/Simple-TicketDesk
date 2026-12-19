using System.ComponentModel.DataAnnotations;
using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// Create/edit ticket form model; DataAnnotations are validated on the server (ModelState) and client (jQuery Validation).
public sealed class TicketFormViewModel
{
    // Id is only populated on edit; it is used to build the POST form route.
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ticket title is required.")]
    [StringLength(200, ErrorMessage = "Ticket title must not exceed 200 characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ticket description is required.")]
    [StringLength(4000, ErrorMessage = "Ticket description must not exceed 4000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Select a ticket category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [EnumDataType(typeof(TicketPriority), ErrorMessage = "Priority is invalid.")]
    [Display(Name = "Priority")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public string? TicketNumber { get; set; }

    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();

    // Attachments are accepted only on the Create form; Edit keeps the existing ticket-level files untouched.
    public List<IFormFile> Files { get; set; } = new();
}

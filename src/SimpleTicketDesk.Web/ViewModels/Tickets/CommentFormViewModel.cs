using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// Ticket comment form model; staff can mark a message internal and every comment can carry attachments.
public sealed class CommentFormViewModel
{
    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(4000, ErrorMessage = "Comment must not exceed 4000 characters.")]
    [Display(Name = "Comment")]
    public string Body { get; set; } = string.Empty;

    [Display(Name = "Internal note")]
    public bool IsInternal { get; set; }

    public List<IFormFile> Files { get; set; } = new();
}

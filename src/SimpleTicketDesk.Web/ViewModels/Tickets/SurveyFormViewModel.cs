using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// Satisfaction survey form shown to the customer once their ticket is closed.
public sealed class SurveyFormViewModel
{
    [Range(1, 5, ErrorMessage = "Select a rating between 1 and 5.")]
    [Display(Name = "Rating")]
    public int Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Feedback must not exceed 1000 characters.")]
    [Display(Name = "Comments")]
    public string? Comment { get; set; }
}

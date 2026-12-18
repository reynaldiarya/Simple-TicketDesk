using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Categories;

// Create/edit category form model with DataAnnotations validation.
public sealed class CategoryFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, ErrorMessage = "Category name must not exceed 100 characters.")]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Active category")]
    public bool IsActive { get; set; } = true;
}

using System.ComponentModel.DataAnnotations;

namespace SimpleTicketDesk.Web.ViewModels.Categories;

// Model form create/edit kategori dengan validasi DataAnnotations.
public sealed class CategoryFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Nama kategori wajib diisi.")]
    [StringLength(100, ErrorMessage = "Nama kategori maksimal 100 karakter.")]
    [Display(Name = "Nama kategori")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Kategori aktif")]
    public bool IsActive { get; set; } = true;
}

using System.ComponentModel.DataAnnotations;
using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// Model form create/edit tiket; DataAnnotations divalidasi server (ModelState) dan client (jQuery Validation).
public sealed class TicketFormViewModel
{
    // Id hanya terisi saat edit; dipakai untuk membentuk route form POST.
    public int? Id { get; set; }

    [Required(ErrorMessage = "Judul tiket wajib diisi.")]
    [StringLength(200, ErrorMessage = "Judul tiket maksimal 200 karakter.")]
    [Display(Name = "Judul")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deskripsi tiket wajib diisi.")]
    [StringLength(4000, ErrorMessage = "Deskripsi tiket maksimal 4000 karakter.")]
    [Display(Name = "Deskripsi")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Pilih kategori tiket.")]
    [Display(Name = "Kategori")]
    public int CategoryId { get; set; }

    [EnumDataType(typeof(TicketPriority), ErrorMessage = "Prioritas tidak valid.")]
    [Display(Name = "Prioritas")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public string? TicketNumber { get; set; }

    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();
}

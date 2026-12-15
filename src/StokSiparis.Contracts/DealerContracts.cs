using System.ComponentModel.DataAnnotations;

namespace StokSiparis.Contracts;

public record DealerDto(int Id, string Name, string City, string? Phone, string TaxNumber, bool IsActive);

public class DealerSaveRequest
{
    [Required(ErrorMessage = "Bayi adı zorunludur.")]
    [StringLength(200, ErrorMessage = "Bayi adı en fazla 200 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şehir zorunludur.")]
    [StringLength(50, ErrorMessage = "Şehir en fazla 50 karakter olabilir.")]
    public string City { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vergi numarası zorunludur.")]
    [RegularExpression(@"^\d{10,11}$", ErrorMessage = "Vergi numarası 10, TC kimlik numarası 11 haneli olmalı ve yalnızca rakam içermelidir.")]
    public string TaxNumber { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

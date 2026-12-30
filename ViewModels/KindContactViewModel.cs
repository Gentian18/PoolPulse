using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Zwemclub.ViewModels;

public class KindContactViewModel
{
    [ValidateNever]
    public string Naam { get; set; } = string.Empty;

    [Required]
    public string? ConcurrencyStamp { get; set; }

    [Display(Name = "E-mailadres")]
    [EmailAddress(ErrorMessage = "Vul een geldig e-mailadres in.")]
    [StringLength(256, ErrorMessage = "Het e-mailadres mag maximaal 256 tekens bevatten.")]
    public string? Email { get; set; }

    [Display(Name = "Gsm-nummer")]
    [Phone(ErrorMessage = "Vul een geldig gsm-nummer in.")]
    [StringLength(50, ErrorMessage = "Het gsm-nummer mag maximaal 50 tekens bevatten.")]
    public string? Telefoonnummer { get; set; }
}

namespace Zwemclub.ViewModels;

public class ParametersViewModel
{
    [Required(ErrorMessage = "Vul de clubnaam in.")]
    [StringLength(256, ErrorMessage = "De clubnaam mag maximaal 256 tekens bevatten.")]
    [Display(Name = "Clubnaam")]
    public string Clubnaam { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Vul een geldig e-mailadres in.")]
    [StringLength(256, ErrorMessage = "Het e-mailadres mag maximaal 256 tekens bevatten.")]
    [Display(Name = "Contact-e-mailadres")]
    public string? ContactEmail { get; set; }

    [Phone(ErrorMessage = "Vul een geldig telefoonnummer in.")]
    [StringLength(50, ErrorMessage = "Het telefoonnummer mag maximaal 50 tekens bevatten.")]
    [Display(Name = "Telefoonnummer")]
    public string? Telefoonnummer { get; set; }

    [StringLength(256, ErrorMessage = "De locatie mag maximaal 256 tekens bevatten.")]
    [Display(Name = "Adres of zwembadlocatie")]
    public string? Locatie { get; set; }
}

using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Zwemclub.ViewModels;

public class EmailSjabloonOverzichtViewModel
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public string Omschrijving { get; set; } = string.Empty;
    public string Onderwerp { get; set; } = string.Empty;
    public IReadOnlyList<string> OntbrekendeVelden { get; set; } = [];
}

public class EmailSjabloonFormulierViewModel
{
    public int Id { get; set; }

    [ValidateNever]
    public string Naam { get; set; } = string.Empty;

    [ValidateNever]
    public string Omschrijving { get; set; } = string.Empty;

    [ValidateNever]
    public IReadOnlyList<string> Velden { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<string> VerplichteVelden { get; set; } = [];

    [Required(ErrorMessage = "Vul een onderwerp in.")]
    [MaxLength(256, ErrorMessage = "Het onderwerp mag maximaal 256 tekens bevatten.")]
    [RegularExpression(@"^[^\r\n]*$", ErrorMessage = "Het onderwerp mag geen regeleinden bevatten.")]
    [Display(Name = "Onderwerp")]
    public string Onderwerp { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vul de inhoud van de e-mail in.")]
    [MaxLength(2000, ErrorMessage = "De inhoud mag maximaal 2000 tekens bevatten.")]
    [Display(Name = "Inhoud")]
    public string Body { get; set; } = string.Empty;
}

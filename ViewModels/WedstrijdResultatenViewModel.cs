namespace Zwemclub.ViewModels;

public class WedstrijdResultatenViewModel
{
    public int? WedstrijdId { get; set; }
    public int? ReeksId { get; set; }
    public List<ResultaatKeuzeViewModel> Wedstrijden { get; set; } = [];
    public List<ResultaatKeuzeViewModel> Reeksen { get; set; } = [];
    public List<ResultaatZwemmerViewModel> Zwemmers { get; set; } = [];
}

public class ResultaatKeuzeViewModel
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public DateOnly? Datum { get; set; }
}

public class ResultaatZwemmerViewModel
{
    public int InschrijvingId { get; set; }
    public string ZwemmerNaam { get; set; } = string.Empty;

    [Display(Name = "Tijd")]
    [MaxLength(16, ErrorMessage = "Geef een geldige tijd in, bijvoorbeeld 32,45 of 1:05,32.")]
    [RegularExpression(ResultaatTijd.Patroon, ErrorMessage = "Geef een geldige tijd in, bijvoorbeeld 32,45 of 1:05,32.")]
    public string? Tijd { get; set; }

    [Display(Name = "Plaats")]
    [RegularExpression(@"^\s*[1-9]\d{0,2}\s*$", ErrorMessage = "De plaats moet een geheel getal van 1 tot 999 zijn.")]
    public string? Plaats { get; set; }
}

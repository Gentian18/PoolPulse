namespace Zwemclub.ViewModels;

public class FaqCategorieViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Titel { get; set; } = string.Empty;
    public string Omschrijving { get; set; } = string.Empty;
    public string Icoon { get; set; } = string.Empty;
    public List<FaqVraagViewModel> Vragen { get; set; } = [];
}

public class FaqVraagViewModel
{
    public string Vraag { get; set; } = string.Empty;
    public string Antwoord { get; set; } = string.Empty;
    public string? LinkTekst { get; set; }
    public string? LinkController { get; set; }
    public string? LinkActie { get; set; }
}

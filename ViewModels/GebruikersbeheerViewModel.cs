namespace Zwemclub.ViewModels;

public class GebruikersbeheerRegelViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Naam { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActief { get; set; }
    public List<string> Rollen { get; set; } = [];
}

public class GebruikersbeheerOverzichtViewModel
{
    public string? Zoekterm { get; set; }
    public string? Rol { get; set; }
    public List<string> BeschikbareRollen { get; set; } = [];
    public List<GebruikersbeheerRegelViewModel> Gebruikers { get; set; } = [];
}

public class GebruikersbeheerDetailsViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Naam { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefoonnummer { get; set; }
    public DateOnly? Geboortedatum { get; set; }
    public string? Geslacht { get; set; }
    public string UniekNummer { get; set; } = string.Empty;
    public string? FederatieNummer { get; set; }
    public bool IsActief { get; set; }
    public string? Zoekterm { get; set; }
    public string? FilterRol { get; set; }
    public string? ConcurrencyStamp { get; set; }
    public List<string> BeschikbareRollen { get; set; } = [];
    public List<string> GeselecteerdeRollen { get; set; } = [];
}

public class FederatieNummerViewModel
{
    public string Id { get; set; } = string.Empty;
    public string? FederatieNummer { get; set; }
    public string? ConcurrencyStamp { get; set; }
    public string? Zoekterm { get; set; }
    public string? FilterRol { get; set; }
}

public class GebruikersbeheerRollenViewModel
{
    public string Id { get; set; } = string.Empty;
    public string? ConcurrencyStamp { get; set; }
    public List<string> Rollen { get; set; } = [];
    public string? Zoekterm { get; set; }
    public string? FilterRol { get; set; }
}

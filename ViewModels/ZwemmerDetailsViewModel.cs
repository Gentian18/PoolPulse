namespace Zwemclub.ViewModels
{
    public class ZwemmerDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string? Naam { get; set; }

        public string? Voornaam { get; set; }

        public DateOnly? Geboortedatum { get; set; }

        public string? FederatieNummer { get; set; }

        public string? ProfielFoto { get; set; }

        public bool IsActief { get; set; }

        public bool ZitInMijnGroep { get; set; }

        public List<TrainerHistoriekViewModel> Historiek { get; set; } = [];
    }
}

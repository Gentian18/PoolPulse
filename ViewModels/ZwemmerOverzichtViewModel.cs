namespace Zwemclub.ViewModels
{
    public class ZwemmerOverzichtViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string? Naam { get; set; }

        public string? Voornaam { get; set; }

        public DateOnly? Geboortedatum { get; set; }

        public bool IsActief { get; set; }

        public bool ZitInMijnGroep { get; set; }
    }
}

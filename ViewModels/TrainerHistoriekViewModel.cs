namespace Zwemclub.ViewModels
{
    public class TrainerHistoriekViewModel
    {
        public string TrainerId { get; set; } = string.Empty;

        public string? Naam { get; set; }

        public string? Voornaam { get; set; }

        public DateOnly DatumVanaf { get; set; }

        public DateOnly DatumTot { get; set; }

        public bool IsHuidigeKoppeling { get; set; }
    }
}

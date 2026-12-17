using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Zwemclub.ViewModels
{
    public class CarpoolToevoegenViewModel
    {
        [Required(ErrorMessage = "Kies een wedstrijd.")]
        [Display(Name = "Wedstrijd")]
        public int? WedstrijdId { get; set; }

        [Required(ErrorMessage = "Vul een vertrekplaats in.")]
        [StringLength(256, ErrorMessage = "De vertrekplaats mag maximaal 256 tekens bevatten.")]
        [Display(Name = "Vertrekplaats")]
        public string VertrekPlaats { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vul een datum en vertrekuur in.")]
        [Display(Name = "Datum en vertrekuur")]
        public DateTime? VertrekUur { get; set; }

        [Required(ErrorMessage = "Vul het aantal beschikbare plaatsen in.")]
        [Range(0, int.MaxValue, ErrorMessage = "Het aantal plaatsen mag niet negatief zijn.")]
        [Display(Name = "Beschikbare plaatsen")]
        public int? AantalBeschikbarePlaatsen { get; set; }

        [BindNever]
        public List<WedstrijdOverzichtViewModel> Wedstrijden { get; set; } = [];
    }

    public class CarpoolOverzichtViewModel
    {
        public int Id { get; set; }
        public string ChauffeurId { get; set; } = string.Empty;
        public bool HeeftAanvraag { get; set; }
        public bool AanvraagBevestigd { get; set; }
        public string WedstrijdNaam { get; set; } = string.Empty;
        public DateOnly WedstrijdDatum { get; set; }
        public string Chauffeur { get; set; } = string.Empty;
        public string VertrekPlaats { get; set; } = string.Empty;
        public DateTime VertrekUur { get; set; }
        public int AantalBeschikbarePlaatsen { get; set; }
    }

    public class CarpoolAanvraagViewModel
    {
        public int Id { get; set; }
        public string Naam { get; set; } = string.Empty;
        public int AantalPersonen { get; set; }
        public bool IsBevestigd { get; set; }
        public DateOnly DatumAanvraag { get; set; }
    }

    public class CarpoolAanvragenViewModel
    {
        public int Id { get; set; }
        public string WedstrijdNaam { get; set; } = string.Empty;
        public DateTime VertrekUur { get; set; }
        public string VertrekPlaats { get; set; } = string.Empty;
        public int AantalBeschikbarePlaatsen { get; set; }
        public List<CarpoolAanvraagViewModel> Aanvragen { get; set; } = [];
    }

    public class CarpoolLijstViewModel
    {
        public int? WedstrijdId { get; set; }
        public List<WedstrijdOverzichtViewModel> Wedstrijden { get; set; } = [];
        public List<CarpoolOverzichtViewModel> Carpools { get; set; } = [];
    }
}

using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Zwemclub.ViewModels
{
    public class AnnuleerInschrijvingViewModel
    {
        public int Id { get; set; }
        [ValidateNever] public string WedstrijdNaam { get; set; } = string.Empty;
        [ValidateNever] public string ReeksNaam { get; set; } = string.Empty;
        public DateOnly Datum { get; set; }
        [ValidateNever] public string Startuur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vul een reden voor de annulering in.")]
        [StringLength(256, ErrorMessage = "De reden mag maximaal 256 tekens bevatten.")]
        [Display(Name = "Reden voor annulering")]
        public string Reden { get; set; } = string.Empty;
    }
}

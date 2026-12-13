namespace Zwemclub.ViewModels
{
    public class WachtwoordWijzigenViewModel
    {
        [Required(ErrorMessage = "Vul je huidige wachtwoord in.")]
        [DataType(DataType.Password)]
        [Display(Name = "Huidig wachtwoord")]
        public string HuidigWachtwoord { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vul een nieuw wachtwoord in.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nieuw wachtwoord")]
        public string NieuwWachtwoord { get; set; } = string.Empty;

        [Required(ErrorMessage = "Herhaal je nieuwe wachtwoord.")]
        [DataType(DataType.Password)]
        [Display(Name = "Herhaal nieuw wachtwoord")]
        [Compare(nameof(NieuwWachtwoord), ErrorMessage = "De wachtwoorden komen niet overeen.")]
        public string BevestigWachtwoord { get; set; } = string.Empty;
    }
}

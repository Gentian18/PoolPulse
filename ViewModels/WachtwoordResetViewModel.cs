namespace Zwemclub.ViewModels
{
    public class WachtwoordResetViewModel
    {
        [Required]
        public string GebruikerId { get; set; } = string.Empty;
        [Required]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vul een nieuw wachtwoord in.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nieuw wachtwoord")]
        public string Wachtwoord { get; set; } = string.Empty;

        [Required(ErrorMessage = "Herhaal je nieuwe wachtwoord.")]
        [DataType(DataType.Password)]
        [Display(Name = "Herhaal nieuw wachtwoord")]
        [Compare(nameof(Wachtwoord), ErrorMessage = "De wachtwoorden komen niet overeen.")]
        public string BevestigWachtwoord { get; set; } = string.Empty;
    }
}

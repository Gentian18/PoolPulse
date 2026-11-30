namespace Zwemclub.ViewModels
{
    public class WachtwoordVergetenViewModel
    {
        [Required(ErrorMessage = "Vul je e-mailadres in.")]
        [EmailAddress(ErrorMessage = "Vul een geldig e-mailadres in.")]
        [MaxLength(256)]
        [Display(Name = "E-mailadres")]
        public string Email { get; set; } = string.Empty;
    }
}

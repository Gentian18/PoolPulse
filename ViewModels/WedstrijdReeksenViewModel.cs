using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Zwemclub.ViewModels;

public class WedstrijdReeksenViewModel
{
    public int WedstrijdId { get; set; }
    public string WedstrijdNaam { get; set; } = string.Empty;
    public DateOnly WedstrijdDatum { get; set; }
    public List<WedstrijdReeksOverzichtViewModel> Reeksen { get; set; } = [];
}

public class WedstrijdReeksOverzichtViewModel
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Geslacht { get; set; } = string.Empty;
    public string Startuur { get; set; } = string.Empty;
    public int Capaciteit { get; set; }
}

public class WedstrijdReeksFormulierViewModel
{
    public int WedstrijdId { get; set; }
    public int? Id { get; set; }
    [ValidateNever]
    public string WedstrijdNaam { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kies een type reeks.")]
    [Display(Name = "Type reeks")]
    public int? ReeksTypeId { get; set; }

    [Required(ErrorMessage = "Kies een geslacht.")]
    [Display(Name = "Geslacht")]
    public int? GeslachtId { get; set; }

    [Required(ErrorMessage = "Vul een startuur in.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Vul een geldig startuur in.")]
    [Display(Name = "Startuur")]
    public string Startuur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vul de capaciteit in.")]
    [Range(1, int.MaxValue, ErrorMessage = "De capaciteit moet minstens 1 zijn.")]
    [Display(Name = "Maximumaantal deelnemers")]
    public int? Capaciteit { get; set; }

    public List<SelectListItem> ReeksTypes { get; set; } = [];
    public List<SelectListItem> Geslachten { get; set; } = [];
}

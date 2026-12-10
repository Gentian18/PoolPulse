namespace Zwemclub.ViewModels;

public class TrainerInschrijvingViewModel
{
    public int? WedstrijdId { get; set; }
    public int? ReeksId { get; set; }
    public List<string> ZwemmerIds { get; set; } = [];
    public List<InschrijvingWedstrijdKeuze> Wedstrijden { get; set; } = [];
    public List<InschrijvingReeksKeuze> Reeksen { get; set; } = [];
    public List<InschrijvingZwemmerKeuze> Zwemmers { get; set; } = [];
    public InschrijvingWedstrijdKeuze? Wedstrijd => Wedstrijden.FirstOrDefault(w => w.Id == WedstrijdId);
    public InschrijvingReeksKeuze? Reeks => Reeksen.FirstOrDefault(r => r.Id == ReeksId);
}

public class InschrijvingWedstrijdKeuze
{
    public int Id { get; set; }
    public string Naam { get; set; } = "";
    public DateOnly Datum { get; set; }
    public DateTime Deadline { get; set; }
}

public class InschrijvingReeksKeuze
{
    public int Id { get; set; }
    public string Naam { get; set; } = "";
    public string Geslacht { get; set; } = "";
    public string Startuur { get; set; } = "";
    public int Capaciteit { get; set; }
    public int ActieveInschrijvingen { get; set; }
    public int VrijePlaatsen => Math.Max(0, Capaciteit - ActieveInschrijvingen);
}

public class InschrijvingZwemmerKeuze
{
    public string Id { get; set; } = "";
    public string Naam { get; set; } = "";
    public bool AlIngeschreven { get; set; }
}

namespace Zwemclub.ViewModels;

public class InschrijvingBevestigenViewModel
{
    public int? WedstrijdId { get; set; }
    public List<InschrijvingBevestigenWedstrijdViewModel> Wedstrijden { get; set; } = [];
    public List<InschrijvingBevestigenRegelViewModel> Inschrijvingen { get; set; } = [];
}

public class InschrijvingBevestigenWedstrijdViewModel
{
    public int Id { get; set; }
    public string Naam { get; set; } = string.Empty;
    public DateOnly Datum { get; set; }
}

public class InschrijvingBevestigenRegelViewModel
{
    public int Id { get; set; }
    public int WedstrijdId { get; set; }
    public string WedstrijdNaam { get; set; } = string.Empty;
    public DateOnly WedstrijdDatum { get; set; }
    public string ZwemmerNaam { get; set; } = string.Empty;
    public string ReeksNaam { get; set; } = string.Empty;
    public string Geslacht { get; set; } = string.Empty;
    public string Startuur { get; set; } = string.Empty;
    public DateTime IngeschrevenOp { get; set; }
}

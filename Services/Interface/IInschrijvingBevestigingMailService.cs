namespace Zwemclub.Services.Interface;

public interface IInschrijvingBevestigingMailService
{
    Task<bool> VerstuurAsync(int inschrijvingId);
}

namespace Zwemclub.Services.Interface;

public interface ICarpoolMailService
{
    Task<bool> VerstuurAanvraagAsync(int aanvraagId);
    Task<bool> VerstuurBevestigingAsync(int aanvraagId);
}

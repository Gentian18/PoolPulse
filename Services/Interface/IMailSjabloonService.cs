namespace Zwemclub.Services.Interface
{
    public interface IMailSjabloonService
    {
        Task<(string Onderwerp, string Bericht)> MaakMailAsync(int sjabloonId, IReadOnlyDictionary<string, string> waarden);
    }
}

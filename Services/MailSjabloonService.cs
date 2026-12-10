namespace Zwemclub.Services
{
    public class MailSjabloonService(IUnitOfWork unitOfWork) : IMailSjabloonService
    {
        public async Task<(string Onderwerp, string Bericht)> MaakMailAsync(int sjabloonId, IReadOnlyDictionary<string, string> waarden)
        {
            var sjabloon = await unitOfWork.Mails.GetByIdAsync(sjabloonId);
            if (sjabloon == null || sjabloon.IsVerwijderd)
                throw new InvalidOperationException($"Het e-mailsjabloon {sjabloonId} bestaat niet.");

            return (MailSjablonen.VulIn(sjabloon.Onderwerp, waarden), MailSjablonen.VulIn(sjabloon.Body, waarden));
        }
    }
}

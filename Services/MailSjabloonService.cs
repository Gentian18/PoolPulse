namespace Zwemclub.Services
{
    public class MailSjabloonService(IUnitOfWork unitOfWork) : IMailSjabloonService
    {
        public async Task<(string Onderwerp, string Bericht)> MaakMailAsync(int sjabloonId, IReadOnlyDictionary<string, string> waarden)
        {
            var sjabloon = await unitOfWork.Mails.GetByIdAsync(sjabloonId);
            if (sjabloon == null || sjabloon.IsVerwijderd)
                throw new InvalidOperationException($"Het e-mailsjabloon {sjabloonId} bestaat niet.");

            // Een onderwerp met regeleinden laat het versturen mislukken, dus vullen we het op één regel in.
            var onderwerpWaarden = waarden.ToDictionary(waarde => waarde.Key, waarde => OpEenRegel(waarde.Value));
            return (MailSjablonen.VulIn(sjabloon.Onderwerp, onderwerpWaarden), MailSjablonen.VulIn(sjabloon.Body, waarden));
        }

        private static string OpEenRegel(string tekst) =>
            string.Join(' ', tekst.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}

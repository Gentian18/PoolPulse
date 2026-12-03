using Zwemclub.Configuration;
using Zwemclub.Data.Repository.Interfaces;
using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository
{
    public class InschrijvingWedstrijdRepository(ZwemclubContext context) : GenericRepository<InschrijvingWedstrijd>(context), IInschrijvingWedstrijdRepository
    {
        public Task<List<ZwemmerInschrijvingViewModel>> GetVoorZwemmerAsync(string zwemmerId)
        {
            return _context.InschrijvingWedstrijden.AsNoTracking()
                .Where(inschrijving => inschrijving.ZwemmerId == zwemmerId && !inschrijving.IsVerwijderd
                    && !inschrijving.WedstrijdReeks.IsVerwijderd && !inschrijving.WedstrijdReeks.Wedstrijd.IsVerwijderd)
                .OrderBy(inschrijving => inschrijving.WedstrijdReeks.Wedstrijd.Datum)
                .ThenBy(inschrijving => inschrijving.WedstrijdReeks.Wedstrijd.Naam)
                .ThenBy(inschrijving => inschrijving.WedstrijdReeks.WedstrijdId)
                .ThenBy(inschrijving => inschrijving.WedstrijdReeks.Startuur)
                .ThenBy(inschrijving => inschrijving.Id)
                .Select(MapperProfile.ZwemmerInschrijving).ToListAsync();
        }
    }
}

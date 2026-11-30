using Zwemclub.Configuration;
using Zwemclub.Data.Repository.Interfaces;
using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository
{
    public class WedstrijdRepository(ZwemclubContext context) : GenericRepository<Wedstrijd>(context), IWedstrijdRepository
    {
        public Task<List<WedstrijdOverzichtViewModel>> GetPubliekOverzichtAsync()
        {
            return _context.Wedstrijden.AsNoTracking()
                .Where(wedstrijd => !wedstrijd.IsVerwijderd)
                .OrderBy(wedstrijd => wedstrijd.Datum)
                .ThenBy(wedstrijd => wedstrijd.Naam)
                .Select(MapperProfile.PubliekOverzicht).ToListAsync();
        }

        public Task<WedstrijdDetailsViewModel?> GetPubliekeDetailsAsync(int id)
        {
            return _context.Wedstrijden.AsNoTracking()
                .Where(wedstrijd => wedstrijd.Id == id && !wedstrijd.IsVerwijderd)
                .Select(MapperProfile.PubliekeDetails).SingleOrDefaultAsync();
        }
    }
}

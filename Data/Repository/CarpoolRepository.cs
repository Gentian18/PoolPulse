using Zwemclub.Configuration;
using Zwemclub.Data.Repository.Interfaces;
using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository
{
    public class CarpoolRepository(ZwemclubContext context) : GenericRepository<Carpool>(context), ICarpoolRepository
    {
        public Task<List<CarpoolOverzichtViewModel>> GetOverzichtAsync(int? wedstrijdId, string gebruikerId)
        {
            var nu = DateTime.Now;
            return _context.Carpools.AsNoTracking()
                .Where(carpool => carpool.IsVerwijderd != true && !carpool.Wedstrijd.IsVerwijderd
                    && carpool.Ouder.IsVerwijderd != true && carpool.VertrekUur > nu)
                .Where(carpool => wedstrijdId == null || carpool.WedstrijdId == wedstrijdId)
                .OrderBy(carpool => carpool.VertrekUur).ThenBy(carpool => carpool.Id)
                .Select(MapperProfile.CarpoolOverzicht(gebruikerId)).ToListAsync();
        }
    }
}

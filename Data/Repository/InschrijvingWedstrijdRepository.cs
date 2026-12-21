using System.Text.RegularExpressions;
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

        public Task<InschrijvingWedstrijd?> GetVoorAnnulerenAsync(int id, string zwemmerId)
        {
            return _context.InschrijvingWedstrijden.AsNoTracking()
                .Include(inschrijving => inschrijving.WedstrijdReeks).ThenInclude(reeks => reeks.Wedstrijd)
                .Include(inschrijving => inschrijving.WedstrijdReeks).ThenInclude(reeks => reeks.ReeksType)
                .SingleOrDefaultAsync(inschrijving => inschrijving.Id == id && inschrijving.ZwemmerId == zwemmerId
                    && !inschrijving.IsVerwijderd && !inschrijving.WedstrijdReeks.IsVerwijderd
                    && !inschrijving.WedstrijdReeks.Wedstrijd.IsVerwijderd);
        }

        public async Task<bool> AnnuleerAsync(int id, string zwemmerId, string reden, DateTime datum)
        {
            var aantal = await _context.InschrijvingWedstrijden
                .Where(inschrijving => inschrijving.Id == id && inschrijving.ZwemmerId == zwemmerId
                    && !inschrijving.IsVerwijderd && inschrijving.DatumAnnulatie == null
                    && inschrijving.DatumDefinitief == null && !inschrijving.WedstrijdReeks.IsVerwijderd
                    && !inschrijving.WedstrijdReeks.Wedstrijd.IsVerwijderd)
                .ExecuteUpdateAsync(wijziging => wijziging
                    .SetProperty(inschrijving => inschrijving.DatumAnnulatie, datum)
                    .SetProperty(inschrijving => inschrijving.RedenAnnulatie, reden));
            return aantal == 1;
        }

        public async Task<List<string?>> GetAnnuleringOntvangersAsync(string zwemmerId, DateOnly datum)
        {
            var zwemmers = _context.Users.Where(gebruiker => gebruiker.Id == zwemmerId);
            var ouders = _context.VoogdZwemmers.Where(koppeling => koppeling.ZwemmerId == zwemmerId &&
                _context.UserRoles.Any(gebruikersRol => gebruikersRol.UserId == koppeling.VoogdId &&
                    _context.Roles.Any(rol => rol.Id == gebruikersRol.RoleId && rol.NormalizedName == "OUDER")))
                .Select(koppeling => koppeling.Voogd);
            var trainers = _context.TrainerGroepen.Where(groep => groep.ZwemmerId == zwemmerId
                && groep.DatumVanaf <= datum &&
                groep.DatumTot > datum &&
                _context.UserRoles.Any(gebruikersRol => gebruikersRol.UserId == groep.TrainerId &&
                    _context.Roles.Any(rol => rol.Id == gebruikersRol.RoleId && rol.NormalizedName == "TRAINER")))
                .Select(groep => groep.Trainer);

            return await zwemmers.Concat(ouders).Concat(trainers)
                .Where(gebruiker => gebruiker.IsActief && gebruiker.IsVerwijderd != true)
                .Select(gebruiker => gebruiker.Email).ToListAsync();
        }
    }
}

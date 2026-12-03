using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository.Interfaces
{
    public interface IInschrijvingWedstrijdRepository : IGenericRepository<InschrijvingWedstrijd>
    {
        Task<List<ZwemmerInschrijvingViewModel>> GetVoorZwemmerAsync(string zwemmerId);
    }
}

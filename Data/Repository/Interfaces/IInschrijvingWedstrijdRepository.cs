using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository.Interfaces
{
    public interface IInschrijvingWedstrijdRepository : IGenericRepository<InschrijvingWedstrijd>
    {
        Task<List<ZwemmerInschrijvingViewModel>> GetVoorZwemmerAsync(string zwemmerId);
        Task<InschrijvingWedstrijd?> GetVoorAnnulerenAsync(int id, string zwemmerId);
        Task<bool> AnnuleerAsync(int id, string zwemmerId, string reden, DateTime datum);
        Task<List<string?>> GetAnnuleringOntvangersAsync(string zwemmerId, DateOnly datum);
    }
}

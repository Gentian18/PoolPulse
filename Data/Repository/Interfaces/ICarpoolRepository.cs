using Zwemclub.ViewModels;

namespace Zwemclub.Data.Repository.Interfaces
{
    public interface ICarpoolRepository : IGenericRepository<Carpool>
    {
        Task<List<CarpoolOverzichtViewModel>> GetOverzichtAsync(int? wedstrijdId, string gebruikerId);
    }
}

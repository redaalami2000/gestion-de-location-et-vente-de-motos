using GestionMotos.ViewModels.Depense;

namespace GestionMotos.Services.Interfaces;

public interface IDepenseService
{
    Task<DepenseListViewModel> GetListAsync(DepenseListViewModel filter);
    Task<DepenseFormViewModel> GetFormAsync(int? id = null);
    Task<(bool Success, string? Error)> SaveAsync(DepenseFormViewModel model);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

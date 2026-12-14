using GestionMotos.ViewModels.Moto;

namespace GestionMotos.Services.Interfaces;

public interface IMotoService
{
    Task<MotoListViewModel> GetListAsync(MotoListViewModel filter);
    Task<MotoFormViewModel?> GetForEditAsync(int id);
    Task<MotoDetailsViewModel?> GetDetailsAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(MotoFormViewModel model);
    Task<(bool Success, string? Error)> UpdateAsync(MotoFormViewModel model);
    Task<(bool Success, string? Error)> ArchiverAsync(int id);
    Task<(bool Success, string? Error)> RestaurerAsync(int id);
}

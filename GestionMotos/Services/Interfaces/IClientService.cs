using GestionMotos.ViewModels.Client;

namespace GestionMotos.Services.Interfaces;

public interface IClientService
{
    Task<ClientListViewModel> GetListAsync(ClientListViewModel filter);
    Task<ClientFormViewModel?> GetForEditAsync(int id);
    Task<ClientDetailsViewModel?> GetDetailsAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(ClientFormViewModel model);
    Task<(bool Success, string? Error)> UpdateAsync(ClientFormViewModel model);
    Task<(bool Success, string? Error)> ArchiverAsync(int id);
    Task<(bool Success, string? Error)> RestaurerAsync(int id);
}

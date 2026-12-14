using GestionMotos.ViewModels.Location;

namespace GestionMotos.Services.Interfaces;

public interface ILocationService
{
    Task<LocationListViewModel> GetListAsync(LocationListViewModel filter);
    Task<LocationFormViewModel> GetForCreateAsync(int? reservationId = null);
    Task<LocationFormViewModel?> GetForEditAsync(int id);
    Task<LocationDetailsViewModel?> GetDetailsAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(LocationFormViewModel model);
    Task<(bool Success, string? Error)> UpdateAsync(LocationFormViewModel model);
    Task<(bool Success, string? Error)> AnnulerAsync(int id);
}

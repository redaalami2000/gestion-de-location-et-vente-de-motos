using GestionMotos.ViewModels.Maintenance;

namespace GestionMotos.Services.Interfaces;

public interface IMaintenanceService
{
    Task<MaintenanceListViewModel> GetListAsync(MaintenanceListViewModel filter);
    Task<MaintenanceFormViewModel> GetFormAsync(int? id = null);
    Task<(bool Success, string? Error)> SaveAsync(MaintenanceFormViewModel model);
    Task<MaintenanceFormViewModel?> GetDetailsAsync(int id);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

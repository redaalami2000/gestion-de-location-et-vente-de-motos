using GestionMotos.ViewModels.Retour;

namespace GestionMotos.Services.Interfaces;

public interface IRetourService
{
    Task<RetourListViewModel> GetListAsync(RetourListViewModel filter);
    Task<RetourFormViewModel> GetForCreateAsync(int? locationId = null);
    Task<(bool Success, string? Error)> CreateAsync(RetourFormViewModel model);
    Task<RetourFormViewModel?> GetPreviewAsync(int locationId, DateTime dateRetour, int kilometrageRetour);
}

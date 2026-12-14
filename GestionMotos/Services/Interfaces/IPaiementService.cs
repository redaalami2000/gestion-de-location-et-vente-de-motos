using GestionMotos.ViewModels.Paiement;

namespace GestionMotos.Services.Interfaces;

public interface IPaiementService
{
    Task<PaiementListViewModel> GetListAsync(PaiementListViewModel filter);
    Task<PaiementFormViewModel> GetForCreateAsync(int? locationId = null, int? venteId = null);
    Task<(bool Success, string? Error)> CreateAsync(PaiementFormViewModel model, string userId);
    Task<(bool Success, string? Error)> AnnulerAsync(int id, string motif);
}

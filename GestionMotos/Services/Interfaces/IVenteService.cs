using GestionMotos.ViewModels.Vente;

namespace GestionMotos.Services.Interfaces;

public interface IVenteService
{
    Task<VenteListViewModel> GetListAsync(VenteListViewModel filter);
    Task<VenteFormViewModel> GetForCreateAsync();
    Task<(bool Success, string? Error, int? VenteId)> CreateAsync(VenteFormViewModel model);
    Task<(bool Success, string? Error, int? VenteId)> CreateDemandeClientAsync(int idClient, int idMoto, string? note);
    Task<(bool Success, string? Error)> ConfirmerAsync(int id);
    Task<VenteDetailsViewModel?> GetDetailsAsync(int id);
    Task<(bool Success, string? Error)> AnnulerAsync(int id);
}

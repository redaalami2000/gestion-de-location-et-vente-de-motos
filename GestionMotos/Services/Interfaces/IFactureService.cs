using GestionMotos.Models;

namespace GestionMotos.Services.Interfaces;

public interface IFactureService
{
    Task<List<Facture>> GetListAsync();
    Task<(bool Success, string? Error, string? FilePath)> GenererFactureVenteAsync(int venteId, string userId, string webRootPath);
    Task<(bool Success, string? Error, string? FilePath)> GenererContratLocationAsync(int locationId, string userId, string webRootPath);
    Task<(bool Success, string? Error, string? FilePath)> GenererRecuPaiementAsync(int paiementId, string userId, string webRootPath);
    Task<(bool Success, string? Error, string? FilePath)> GenererRecuRestitutionCautionAsync(int locationId, string userId, string webRootPath);
    Task<(bool Success, string? Error, string? FilePath)> GenererRapportAsync(DateTime? du, DateTime? au, string userId, string webRootPath);
}

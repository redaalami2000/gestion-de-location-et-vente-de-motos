using GestionMotos.ViewModels.Reservation;

namespace GestionMotos.Services.Interfaces;

public interface IReservationService
{
    Task<ReservationListViewModel> GetListAsync(ReservationListViewModel filter);
    Task<ReservationFormViewModel?> GetForCreateAsync();
    Task<ReservationFormViewModel?> GetForEditAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(ReservationFormViewModel model);
    Task<(bool Success, string? Error)> UpdateAsync(ReservationFormViewModel model);
    Task<(bool Success, string? Error)> ConfirmerAsync(int id);
    Task<(bool Success, string? Error)> AnnulerAsync(int id);
    Task<ReservationFormViewModel> RemplirListesAsync(ReservationFormViewModel model);
}

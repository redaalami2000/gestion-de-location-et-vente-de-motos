using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Reservation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class ReservationController : Controller
{
    private readonly IReservationService _reservationService;

    public ReservationController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ReservationListViewModel filter)
    {
        var model = await _reservationService.GetListAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = await _reservationService.GetForCreateAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _reservationService.RemplirListesAsync(model);
            return View(model);
        }

        var (success, error) = await _reservationService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement.");
            await _reservationService.RemplirListesAsync(model);
            return View(model);
        }

        TempData["Success"] = "Réservation créée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _reservationService.GetForEditAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationFormViewModel model)
    {
        if (id != model.IdReservation) return BadRequest();
        if (!ModelState.IsValid)
        {
            await _reservationService.RemplirListesAsync(model);
            return View(model);
        }

        var (success, error) = await _reservationService.UpdateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de la modification.");
            await _reservationService.RemplirListesAsync(model);
            return View(model);
        }

        TempData["Success"] = "Réservation modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmer(int id)
    {
        var (success, error) = await _reservationService.ConfirmerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Réservation confirmée." : error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var (success, error) = await _reservationService.AnnulerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Réservation annulée." : error;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ConvertirEnLocation(int id)
    {
        // La création de location (avec pré-remplissage) sera traitée par le module Location.
        return RedirectToAction("Create", "Location", new { reservationId = id });
    }
}

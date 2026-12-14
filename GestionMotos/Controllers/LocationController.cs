using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Location;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class LocationController : Controller
{
    private readonly ILocationService _locationService;

    public LocationController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] LocationListViewModel filter)
    {
        var model = await _locationService.GetListAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _locationService.GetDetailsAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? reservationId)
    {
        var model = await _locationService.GetForCreateAsync(reservationId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LocationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refill = await _locationService.GetForCreateAsync(model.IdReservation);
            model.Clients = refill.Clients;
            model.Motos = refill.Motos;
            model.ReservationsConfirmees = refill.ReservationsConfirmees;
            return View(model);
        }

        var (success, error) = await _locationService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement.");
            var refill = await _locationService.GetForCreateAsync(model.IdReservation);
            model.Clients = refill.Clients;
            model.Motos = refill.Motos;
            model.ReservationsConfirmees = refill.ReservationsConfirmees;
            return View(model);
        }

        TempData["Success"] = "Location créée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _locationService.GetForEditAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LocationFormViewModel model)
    {
        if (id != model.IdLocation) return BadRequest();
        if (!ModelState.IsValid)
        {
            var refill = await _locationService.GetForCreateAsync(model.IdReservation);
            model.Clients = refill.Clients;
            model.Motos = refill.Motos;
            model.ReservationsConfirmees = refill.ReservationsConfirmees;
            return View(model);
        }

        var (success, error) = await _locationService.UpdateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de la modification.");
            var refill = await _locationService.GetForCreateAsync(model.IdReservation);
            model.Clients = refill.Clients;
            model.Motos = refill.Motos;
            model.ReservationsConfirmees = refill.ReservationsConfirmees;
            return View(model);
        }

        TempData["Success"] = "Location modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var (success, error) = await _locationService.AnnulerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Location annulée." : error;
        return RedirectToAction(nameof(Index));
    }
}

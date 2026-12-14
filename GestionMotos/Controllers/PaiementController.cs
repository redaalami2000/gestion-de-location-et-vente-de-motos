using System.Security.Claims;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Paiement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize]
public class PaiementController : Controller
{
    private readonly IPaiementService _paiementService;

    public PaiementController(IPaiementService paiementService)
    {
        _paiementService = paiementService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] PaiementListViewModel filter)
    {
        var model = await _paiementService.GetListAsync(filter);
        return View(model);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    [HttpGet]
    public async Task<IActionResult> Create(int? locationId, int? venteId)
    {
        var model = await _paiementService.GetForCreateAsync(locationId, venteId);
        return View(model);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaiementFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refill = await _paiementService.GetForCreateAsync(model.IdLocation, model.IdVente);
            model.Locations = refill.Locations;
            model.Ventes = refill.Ventes;
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var (success, error) = await _paiementService.CreateAsync(model, userId);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement.");
            var refill = await _paiementService.GetForCreateAsync(model.IdLocation, model.IdVente);
            model.Locations = refill.Locations;
            model.Ventes = refill.Ventes;
            return View(model);
        }

        TempData["Success"] = "Paiement enregistré avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id, string motif)
    {
        var (success, error) = await _paiementService.AnnulerAsync(id, motif);
        TempData[success ? "Success" : "Error"] = success ? "Paiement annulé." : error;
        return RedirectToAction(nameof(Index));
    }
}

using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Vente;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize]
public class VenteController : Controller
{
    private readonly IVenteService _venteService;
    private readonly ILogger<VenteController> _logger;

    public VenteController(IVenteService venteService, ILogger<VenteController> logger)
    {
        _venteService = venteService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] VenteListViewModel filter)
    {
        var model = await _venteService.GetListAsync(filter);
        return View(model);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = await _venteService.GetForCreateAsync();
        return View(model);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VenteFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refill = await _venteService.GetForCreateAsync();
            model.Clients = refill.Clients;
            model.MotosDisponibles = refill.MotosDisponibles;
            return View(model);
        }

        var (success, error, venteId) = await _venteService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement de la vente.");
            var refill = await _venteService.GetForCreateAsync();
            model.Clients = refill.Clients;
            model.MotosDisponibles = refill.MotosDisponibles;
            return View(model);
        }

        TempData["Success"] = "Vente enregistrée avec succès.";
        return RedirectToAction(nameof(Details), new { id = venteId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _venteService.GetDetailsAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmer(int id)
    {
        var (success, error) = await _venteService.ConfirmerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Vente confirmée." : (error ?? "Erreur lors de la confirmation.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var (success, error) = await _venteService.AnnulerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Vente annulée." : (error ?? "Erreur lors de l'annulation.");
        return RedirectToAction(nameof(Details), new { id });
    }
}

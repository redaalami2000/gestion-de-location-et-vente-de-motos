using System.Security.Claims;
using GestionMotos.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize]
public class FactureController : Controller
{
    private readonly IFactureService _service;
    private readonly IWebHostEnvironment _env;
    public FactureController(IFactureService service, IWebHostEnvironment env) { _service = service; _env = env; }

    public async Task<IActionResult> Index() => View(await _service.GetListAsync());

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    public async Task<IActionResult> GenererVente(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var (ok, error, path) = await _service.GenererFactureVenteAsync(id, userId, _env.WebRootPath);
        if (!ok) { TempData["Error"] = error; return RedirectToAction("Details", "Vente", new { id }); }
        TempData["Success"] = "Facture de vente générée.";
        return Redirect(path!);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    public async Task<IActionResult> GenererContrat(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var (ok, error, path) = await _service.GenererContratLocationAsync(id, userId, _env.WebRootPath);
        if (!ok) { TempData["Error"] = error; return RedirectToAction("Details", "Location", new { id }); }
        TempData["Success"] = "Contrat de location généré.";
        return Redirect(path!);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    public async Task<IActionResult> GenererRecuPaiement(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var (ok, error, path) = await _service.GenererRecuPaiementAsync(id, userId, _env.WebRootPath);
        if (!ok) { TempData["Error"] = error; return RedirectToAction("Index", "Paiement"); }
        TempData["Success"] = "Reçu de paiement généré.";
        return Redirect(path!);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire,Caissier")]
    public async Task<IActionResult> GenererRecuCaution(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var (ok, error, path) = await _service.GenererRecuRestitutionCautionAsync(id, userId, _env.WebRootPath);
        if (!ok) { TempData["Error"] = error; return RedirectToAction("Details", "Location", new { id }); }
        TempData["Success"] = "Reçu de restitution de caution généré.";
        return Redirect(path!);
    }

    [Authorize(Roles = "Administrateur,Gestionnaire")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenererRapport(DateTime? du, DateTime? au)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var (ok, error, path) = await _service.GenererRapportAsync(du, au, userId, _env.WebRootPath);
        if (!ok) { TempData["Error"] = error; return RedirectToAction(nameof(Index)); }
        TempData["Success"] = "Rapport généré.";
        return Redirect(path!);
    }
}

using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Depense;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class DepenseController : Controller
{
    private readonly IDepenseService _service;
    public DepenseController(IDepenseService service) { _service = service; }

    public async Task<IActionResult> Index([FromQuery] DepenseListViewModel filter) => View(await _service.GetListAsync(filter));

    [HttpGet]
    public async Task<IActionResult> Create() => View("Form", await _service.GetFormAsync());

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _service.GetFormAsync(id);
        if (model.IdDepense == null) return NotFound();
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(DepenseFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refill = await _service.GetFormAsync(model.IdDepense);
            model.Motos = refill.Motos;
            return View("Form", model);
        }
        var (ok, error) = await _service.SaveAsync(model);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur.");
            var refill = await _service.GetFormAsync(model.IdDepense);
            model.Motos = refill.Motos;
            return View("Form", model);
        }
        TempData["Success"] = "Dépense enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _service.DeleteAsync(id);
        TempData[ok ? "Success" : "Error"] = ok ? "Dépense supprimée." : error;
        return RedirectToAction(nameof(Index));
    }
}

using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Maintenance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class MaintenanceController : Controller
{
    private readonly IMaintenanceService _service;
    public MaintenanceController(IMaintenanceService service) { _service = service; }

    public async Task<IActionResult> Index([FromQuery] MaintenanceListViewModel filter) => View(await _service.GetListAsync(filter));

    [HttpGet]
    public async Task<IActionResult> Create() => View("Form", await _service.GetFormAsync());

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _service.GetFormAsync(id);
        if (model.IdMaintenance == null) return NotFound();
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(MaintenanceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refill = await _service.GetFormAsync(model.IdMaintenance);
            model.Motos = refill.Motos;
            return View("Form", model);
        }
        var (ok, error) = await _service.SaveAsync(model);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur.");
            var refill = await _service.GetFormAsync(model.IdMaintenance);
            model.Motos = refill.Motos;
            return View("Form", model);
        }
        TempData["Success"] = "Maintenance enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, error) = await _service.DeleteAsync(id);
        TempData[ok ? "Success" : "Error"] = ok ? "Maintenance supprimée." : error;
        return RedirectToAction(nameof(Index));
    }
}

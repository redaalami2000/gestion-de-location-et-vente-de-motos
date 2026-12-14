using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Moto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class MotoController : Controller
{
    private readonly IMotoService _motoService;

    public MotoController(IMotoService motoService)
    {
        _motoService = motoService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] MotoListViewModel filter)
    {
        var model = await _motoService.GetListAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _motoService.GetDetailsAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MotoFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MotoFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (success, error) = await _motoService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement.");
            return View(model);
        }

        TempData["Success"] = "Moto ajoutée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _motoService.GetForEditAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MotoFormViewModel model)
    {
        if (id != model.IdMoto) return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var (success, error) = await _motoService.UpdateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de la modification.");
            return View(model);
        }

        TempData["Success"] = "Moto modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archiver(int id)
    {
        var (success, error) = await _motoService.ArchiverAsync(id);
        if (!success)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Moto archivée.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restaurer(int id)
    {
        var (success, error) = await _motoService.RestaurerAsync(id);
        if (!success)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Moto restaurée.";

        return RedirectToAction(nameof(Index), new { AfficherArchives = true });
    }
}

using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class ClientController : Controller
{
    private readonly IClientService _clientService;

    public ClientController(IClientService clientService)
    {
        _clientService = clientService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ClientListViewModel filter)
    {
        var model = await _clientService.GetListAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _clientService.GetDetailsAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClientFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClientFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _clientService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement.");
            return View(model);
        }

        TempData["Success"] = "Client ajouté avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _clientService.GetForEditAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClientFormViewModel model)
    {
        if (id != model.IdClient) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _clientService.UpdateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de la modification.");
            return View(model);
        }

        TempData["Success"] = "Client modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archiver(int id)
    {
        var (success, error) = await _clientService.ArchiverAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Client archivé." : (error ?? "Erreur lors de l'archivage.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restaurer(int id)
    {
        var (success, error) = await _clientService.RestaurerAsync(id);
        TempData[success ? "Success" : "Error"] = success ? "Client restauré." : (error ?? "Erreur lors de la restauration.");
        return RedirectToAction(nameof(Index), new { AfficherArchives = true });
    }
}

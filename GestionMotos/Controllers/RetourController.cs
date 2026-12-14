using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Retour;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionMotos.Controllers;

[Authorize(Roles = "Administrateur,Gestionnaire")]
public class RetourController : Controller
{
    private readonly IRetourService _retourService;

    public RetourController(IRetourService retourService)
    {
        _retourService = retourService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RetourListViewModel filter)
    {
        var model = await _retourService.GetListAsync(filter);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? locationId)
    {
        var model = await _retourService.GetForCreateAsync(locationId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RetourFormViewModel model, string? actionType)
    {
        // Bouton "Calculer" : recalculer l'aperçu sans enregistrer
        if (string.Equals(actionType, "calculer", StringComparison.OrdinalIgnoreCase))
        {
            var preview = await _retourService.GetPreviewAsync(model.IdLocation, model.DateRetour, model.KilometrageRetour);
            if (preview == null) return NotFound();
            // conserver les saisies utilisateur
            preview.EtatMoto = model.EtatMoto;
            preview.Observations = model.Observations;
            preview.MontantRetenu = model.MontantRetenu;
            preview.MettreEnMaintenance = model.MettreEnMaintenance;
            // recalculer restitution avec retenue saisie
            var restitution = preview.CautionLocation - preview.PenaliteRetard - preview.MontantRetenu;
            preview.MontantCautionRestituee = restitution < 0 ? 0 : restitution;
            ModelState.Clear();
            return View(preview);
        }

        if (!ModelState.IsValid)
        {
            var refill = await _retourService.GetForCreateAsync(model.IdLocation);
            model.LocationsEnCours = refill.LocationsEnCours;
            model.ClientNom = refill.ClientNom;
            model.MotoNom = refill.MotoNom;
            model.DateRetourPrevue = refill.DateRetourPrevue;
            model.CautionLocation = refill.CautionLocation;
            model.PenaliteParJour = refill.PenaliteParJour;
            return View(model);
        }

        var (success, error) = await _retourService.CreateAsync(model);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur lors de l'enregistrement du retour.");
            var refill = await _retourService.GetForCreateAsync(model.IdLocation);
            model.LocationsEnCours = refill.LocationsEnCours;
            model.ClientNom = refill.ClientNom;
            model.MotoNom = refill.MotoNom;
            model.DateRetourPrevue = refill.DateRetourPrevue;
            model.CautionLocation = refill.CautionLocation;
            model.PenaliteParJour = refill.PenaliteParJour;
            return View(model);
        }

        TempData["Success"] = "Retour enregistré et location clôturée.";
        return RedirectToAction(nameof(Index));
    }
}

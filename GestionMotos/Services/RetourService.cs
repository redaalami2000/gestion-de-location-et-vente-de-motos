using System.Data;
using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Retour;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class RetourService : IRetourService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RetourService> _logger;

    public RetourService(ApplicationDbContext context, IConfiguration configuration, ILogger<RetourService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<RetourListViewModel> GetListAsync(RetourListViewModel filter)
    {
        var query = _context.Retours
            .AsNoTracking()
            .Include(r => r.Location)!.ThenInclude(l => l.Client)
            .Include(r => r.Location)!.ThenInclude(l => l.Moto)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(x =>
                (x.Location != null && x.Location.Client != null && (x.Location.Client.Nom.ToLower().Contains(r) || x.Location.Client.Prenom.ToLower().Contains(r) || x.Location.Client.CIN.ToLower().Contains(r))) ||
                (x.Location != null && x.Location.Moto != null && (x.Location.Moto.Marque.ToLower().Contains(r) || x.Location.Moto.Modele.ToLower().Contains(r) || (x.Location.Moto.Immatriculation != null && x.Location.Moto.Immatriculation.ToLower().Contains(r)))));
        }

        filter.Retours = await query
            .OrderByDescending(r => r.DateRetour)
            .Select(r => new RetourListItemViewModel
            {
                IdRetour = r.IdRetour,
                IdLocation = r.IdLocation,
                Client = r.Location != null && r.Location.Client != null ? r.Location.Client.NomComplet : "-",
                Moto = r.Location != null && r.Location.Moto != null ? r.Location.Moto.NomComplet : "-",
                DateRetour = r.DateRetour,
                PenaliteRetard = r.PenaliteRetard,
                MontantRetenu = r.MontantRetenu,
                MontantCautionRestituee = r.MontantCautionRestituee
            })
            .ToListAsync();

        return filter;
    }

    public async Task<RetourFormViewModel> GetForCreateAsync(int? locationId = null)
    {
        var model = new RetourFormViewModel();
        if (locationId.HasValue)
            model.IdLocation = locationId.Value;

        await ChargerLocationsAsync(model);

        if (model.IdLocation > 0)
            await AppliquerInfosLocationAsync(model);

        return model;
    }

    public async Task<RetourFormViewModel?> GetPreviewAsync(int locationId, DateTime dateRetour, int kilometrageRetour)
    {
        var model = new RetourFormViewModel
        {
            IdLocation = locationId,
            DateRetour = dateRetour,
            KilometrageRetour = kilometrageRetour
        };
        await ChargerLocationsAsync(model);
        if (model.IdLocation <= 0) return model;
        await AppliquerInfosLocationAsync(model);
        return model;
    }

    public async Task<(bool Success, string? Error)> CreateAsync(RetourFormViewModel model)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
        var location = await _context.Locations
            .Include(l => l.Moto)
            .Include(l => l.Retour)
            .FirstOrDefaultAsync(l => l.IdLocation == model.IdLocation);

        if (location == null) { await tx.RollbackAsync(); return (false, "Location introuvable."); }
        if (location.Statut == StatutLocation.Annulee) { await tx.RollbackAsync(); return (false, "Impossible d'enregistrer un retour pour une location annulée."); }
        if (location.Retour != null) { await tx.RollbackAsync(); return (false, "Un retour a déjà été enregistré pour cette location."); }
        if (model.DateRetour.Date < location.DateLocation.Date) { await tx.RollbackAsync(); return (false, "La date de retour ne peut pas être antérieure à la date de départ."); }
        if (location.Moto != null && model.KilometrageRetour < location.Moto.Kilometrage)
        {
            await tx.RollbackAsync();
            return (false, "Le kilométrage de retour ne peut pas être inférieur au kilométrage actuel de la moto.");
        }

        var penaliteParJour = GetPenaliteParJour();
        var joursRetard = Math.Max(0, (model.DateRetour.Date - location.DateRetourPrevue.Date).Days);
        var penaliteCalculee = joursRetard * penaliteParJour;

        // Si l'utilisateur laisse 0 mais qu'il y a retard, on applique le barème. S'il saisit une valeur, on la respecte.
        var penaliteRetard = model.PenaliteRetard > 0 ? model.PenaliteRetard : penaliteCalculee;
        var montantRetenu = model.MontantRetenu;
        if (montantRetenu < 0) montantRetenu = 0;

        var cautionRestituee = location.Caution - penaliteRetard - montantRetenu;
        if (cautionRestituee < 0) cautionRestituee = 0;

        var retour = new Retour
        {
            IdLocation = location.IdLocation,
            DateRetour = model.DateRetour.Date,
            KilometrageRetour = model.KilometrageRetour,
            EtatMoto = model.EtatMoto.Trim(),
            Observations = string.IsNullOrWhiteSpace(model.Observations) ? null : model.Observations.Trim(),
            PenaliteRetard = penaliteRetard,
            MontantRetenu = montantRetenu,
            MontantCautionRestituee = cautionRestituee
        };

        _context.Retours.Add(retour);

        location.DateRetourReelle = model.DateRetour.Date;
        location.Penalite = penaliteRetard;
        location.Statut = StatutLocation.Terminee;

        if (location.Moto != null)
        {
            location.Moto.Kilometrage = model.KilometrageRetour;

            if (model.MettreEnMaintenance)
            {
                location.Moto.StatutTechnique = StatutTechnique.EnMaintenance;
                location.Moto.DisponibleLocation = false;
            }
            else if (!location.Moto.EstVendue && !location.Moto.EstArchive)
            {
                var autreActive = await _context.Locations.AnyAsync(l =>
                    l.IdMoto == location.Moto.IdMoto &&
                    l.IdLocation != location.IdLocation &&
                    (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard));
                var reservee = await _context.Reservations.AnyAsync(r =>
                    r.IdMoto == location.Moto.IdMoto &&
                    (r.Statut == StatutReservation.Confirmee || r.Statut == StatutReservation.EnAttente) &&
                    r.DateFin.Date >= DateTime.Today);

                location.Moto.StatutTechnique = StatutTechnique.Disponible;
                location.Moto.DisponibleLocation = !autreActive;
                // DisponibleVente reste inchangé sauf vente
            }
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB enregistrement retour pour location {Id}", model.IdLocation);
            return (false, "Impossible d'enregistrer le retour. Vérifiez les données saisies.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur enregistrement retour pour location {Id}", model.IdLocation);
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement du retour.");
        }
    }

    private async Task ChargerLocationsAsync(RetourFormViewModel model)
    {
        var locations = await _context.Locations
            .AsNoTracking()
            .Include(l => l.Client)
            .Include(l => l.Moto)
            .Where(l => (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard) && l.Retour == null)
            .OrderByDescending(l => l.DateLocation)
            .ToListAsync();

        model.LocationsEnCours = locations.Select(l => new SelectListItem
        {
            Value = l.IdLocation.ToString(),
            Text = $"#{l.IdLocation} - {(l.Client != null ? l.Client.NomComplet : "-")} / {(l.Moto != null ? l.Moto.NomComplet : "-")} (retour prévu {l.DateRetourPrevue:dd/MM/yyyy})"
        }).ToList();
    }

    private async Task AppliquerInfosLocationAsync(RetourFormViewModel model)
    {
        var location = await _context.Locations
            .AsNoTracking()
            .Include(l => l.Client)
            .Include(l => l.Moto)
            .FirstOrDefaultAsync(l => l.IdLocation == model.IdLocation);

        if (location == null) return;

        model.ClientNom = location.Client?.NomComplet;
        model.MotoNom = location.Moto?.NomComplet;
        model.DateRetourPrevue = location.DateRetourPrevue;
        model.CautionLocation = location.Caution;
        model.PenaliteParJour = GetPenaliteParJour();
        if (model.KilometrageRetour == 0 && location.Moto != null)
            model.KilometrageRetour = location.Moto.Kilometrage;

        var joursRetard = Math.Max(0, (model.DateRetour.Date - location.DateRetourPrevue.Date).Days);
        model.PenaliteRetard = joursRetard * model.PenaliteParJour;
        var cautionRestituee = location.Caution - model.PenaliteRetard - model.MontantRetenu;
        model.MontantCautionRestituee = cautionRestituee < 0 ? 0 : cautionRestituee;
    }

    private int GetPenaliteParJour()
    {
        var value = _configuration["ReglesMetier:PenaliteRetardParJour"];
        return int.TryParse(value, out var p) && p >= 0 ? p : 100;
    }
}

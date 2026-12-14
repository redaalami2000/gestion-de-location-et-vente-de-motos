using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Maintenance;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class MaintenanceService : IMaintenanceService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<MaintenanceService> _logger;
    public MaintenanceService(ApplicationDbContext context, ILogger<MaintenanceService> logger) { _context = context; _logger = logger; }

    public async Task<MaintenanceListViewModel> GetListAsync(MaintenanceListViewModel filter)
    {
        var q = _context.Maintenances.AsNoTracking().Include(m => m.Moto).AsQueryable();
        if (filter.Statut.HasValue) q = q.Where(m => m.Statut == filter.Statut.Value);
        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            q = q.Where(m => m.Description.ToLower().Contains(r) || (m.Moto != null && (m.Moto.Marque.ToLower().Contains(r) || m.Moto.Modele.ToLower().Contains(r) || m.Moto.NumeroChassis.ToLower().Contains(r))));
        }
        filter.Items = await q.OrderByDescending(m => m.DateDebut).ThenByDescending(m => m.IdMaintenance)
            .Select(m => new MaintenanceItemViewModel
            {
                IdMaintenance = m.IdMaintenance,
                Moto = m.Moto != null ? m.Moto.Marque + " " + m.Moto.Modele : "-",
                TypeIntervention = m.TypeIntervention,
                Description = m.Description,
                DateDebut = m.DateDebut,
                DateFin = m.DateFin,
                Cout = m.Cout,
                Statut = m.Statut
            }).ToListAsync();
        return filter;
    }

    public async Task<MaintenanceFormViewModel> GetFormAsync(int? id = null)
    {
        var model = new MaintenanceFormViewModel();
        if (id.HasValue)
        {
            var m = await _context.Maintenances.AsNoTracking().FirstOrDefaultAsync(x => x.IdMaintenance == id.Value);
            if (m == null) return await ChargerMotos(model);
            model.IdMaintenance = m.IdMaintenance;
            model.IdMoto = m.IdMoto;
            model.TypeIntervention = m.TypeIntervention;
            model.Description = m.Description;
            model.DateDebut = m.DateDebut;
            model.DateFin = m.DateFin;
            model.Cout = m.Cout;
            model.Mecanicien = m.Mecanicien;
            model.Statut = m.Statut;
        }
        await ChargerMotos(model);
        return model;
    }

    public async Task<MaintenanceFormViewModel?> GetDetailsAsync(int id)
    {
        var m = await _context.Maintenances.AsNoTracking().Include(x => x.Moto).FirstOrDefaultAsync(x => x.IdMaintenance == id);
        if (m == null) return null;
        return new MaintenanceFormViewModel
        {
            IdMaintenance = m.IdMaintenance, IdMoto = m.IdMoto, TypeIntervention = m.TypeIntervention, Description = m.Description,
            DateDebut = m.DateDebut, DateFin = m.DateFin, Cout = m.Cout, Mecanicien = m.Mecanicien, Statut = m.Statut,
            Motos = new List<SelectListItem> { new() { Value = m.IdMoto.ToString(), Text = m.Moto != null ? m.Moto.Marque+" "+m.Moto.Modele : "-" } }
        };
    }

    public async Task<(bool Success, string? Error)> SaveAsync(MaintenanceFormViewModel model)
    {
        try
        {
            var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
            if (moto == null) return (false, "Moto introuvable.");
            if (model.DateFin.HasValue && model.DateFin.Value.Date < model.DateDebut.Date) return (false, "La date de fin ne peut pas être avant la date de début.");

            Models.Maintenance entity;
            if (model.IdMaintenance.HasValue)
            {
                var existing = await _context.Maintenances.FirstOrDefaultAsync(m => m.IdMaintenance == model.IdMaintenance.Value);
                if (existing == null) return (false, "Maintenance introuvable.");
                entity = existing;
            }
            else
            {
                entity = new Models.Maintenance();
                _context.Maintenances.Add(entity);
            }

            entity.IdMoto = model.IdMoto;
            entity.TypeIntervention = model.TypeIntervention;
            entity.Description = (model.Description ?? string.Empty).Trim();
            entity.DateDebut = model.DateDebut.Date;
            entity.DateFin = model.DateFin?.Date;
            entity.Cout = model.Cout;
            entity.Mecanicien = string.IsNullOrWhiteSpace(model.Mecanicien) ? null : model.Mecanicien.Trim();
            entity.Statut = model.Statut;

            // Règle métier: maintenance en cours/planifiée => moto en maintenance
            if (entity.Statut == StatutMaintenance.EnCours || entity.Statut == StatutMaintenance.Planifiee)
            {
                if (!moto.EstVendue && !moto.EstArchive)
                {
                    moto.StatutTechnique = StatutTechnique.EnMaintenance;
                    moto.DisponibleLocation = false;
                }
            }
            else if (entity.Statut == StatutMaintenance.Terminee || entity.Statut == StatutMaintenance.Annulee)
            {
                var autreActive = await _context.Maintenances.AnyAsync(x => x.IdMoto == moto.IdMoto && x.IdMaintenance != entity.IdMaintenance && (x.Statut == StatutMaintenance.EnCours || x.Statut == StatutMaintenance.Planifiee));
                var locationActive = await _context.Locations.AnyAsync(l => l.IdMoto == moto.IdMoto && (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard));
                if (!autreActive && !moto.EstVendue && !moto.EstArchive)
                {
                    moto.StatutTechnique = StatutTechnique.Disponible;
                    moto.DisponibleVente = true;
                    moto.DisponibleLocation = !locationActive;
                }
            }

            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur DB lors de l'enregistrement de la maintenance");
            return (false, "Impossible d'enregistrer la maintenance. Vérifiez les champs saisis.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de l'enregistrement de la maintenance");
            return (false, "Une erreur inattendue est survenue.");
        }
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        try
        {
            var m = await _context.Maintenances.FirstOrDefaultAsync(x => x.IdMaintenance == id);
            if (m == null) return (false, "Maintenance introuvable.");
            _context.Maintenances.Remove(m);
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la maintenance {Id}", id);
            return (false, "Impossible de supprimer cette maintenance.");
        }
    }

    private async Task<MaintenanceFormViewModel> ChargerMotos(MaintenanceFormViewModel model)
    {
        model.Motos = await _context.Motos.AsNoTracking().Where(m => !m.EstArchive)
            .OrderBy(m => m.Marque).ThenBy(m => m.Modele)
            .Select(m => new SelectListItem { Value = m.IdMoto.ToString(), Text = m.Marque + " " + m.Modele + " (" + m.NumeroChassis + ")" })
            .ToListAsync();
        return model;
    }
}

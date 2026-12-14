using GestionMotos.Data;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Depense;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class DepenseService : IDepenseService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DepenseService> _logger;
    public DepenseService(ApplicationDbContext context, ILogger<DepenseService> logger) { _context = context; _logger = logger; }

    public async Task<DepenseListViewModel> GetListAsync(DepenseListViewModel filter)
    {
        var q = _context.Depenses.AsNoTracking().Include(d => d.Moto).AsQueryable();
        if (filter.Categorie.HasValue) q = q.Where(d => d.Categorie == filter.Categorie.Value);
        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            q = q.Where(d => d.Libelle.ToLower().Contains(r) || (d.Reference != null && d.Reference.ToLower().Contains(r)) || (d.Moto != null && (d.Moto.Marque.ToLower().Contains(r) || d.Moto.Modele.ToLower().Contains(r))));
        }
        filter.Items = await q.OrderByDescending(d => d.DateDepense).ThenByDescending(d => d.IdDepense)
            .Select(d => new DepenseItemViewModel
            {
                IdDepense = d.IdDepense,
                Libelle = d.Libelle,
                Categorie = d.Categorie,
                Montant = d.Montant,
                DateDepense = d.DateDepense,
                Moto = d.Moto != null ? d.Moto.Marque + " " + d.Moto.Modele : null,
                Reference = d.Reference
            }).ToListAsync();
        return filter;
    }

    public async Task<DepenseFormViewModel> GetFormAsync(int? id = null)
    {
        var model = new DepenseFormViewModel();
        if (id.HasValue)
        {
            var d = await _context.Depenses.AsNoTracking().FirstOrDefaultAsync(x => x.IdDepense == id.Value);
            if (d != null)
            {
                model.IdDepense = d.IdDepense; model.Libelle = d.Libelle; model.Categorie = d.Categorie; model.Montant = d.Montant;
                model.DateDepense = d.DateDepense; model.Description = d.Description; model.Reference = d.Reference; model.IdMoto = d.IdMoto;
            }
        }
        model.Motos = await _context.Motos.AsNoTracking().Where(m => !m.EstArchive).OrderBy(m => m.Marque).ThenBy(m => m.Modele)
            .Select(m => new SelectListItem { Value = m.IdMoto.ToString(), Text = m.Marque + " " + m.Modele + " (" + m.NumeroChassis + ")" }).ToListAsync();
        return model;
    }

    public async Task<(bool Success, string? Error)> SaveAsync(DepenseFormViewModel model)
    {
        try
        {
            Models.Depense entity;
            if (model.IdDepense.HasValue)
            {
                entity = await _context.Depenses.FirstOrDefaultAsync(x => x.IdDepense == model.IdDepense.Value);
                if (entity == null) return (false, "Dépense introuvable.");
            }
            else { entity = new Models.Depense(); _context.Depenses.Add(entity); }

            entity.Libelle = model.Libelle.Trim();
            entity.Categorie = model.Categorie;
            entity.Montant = model.Montant;
            entity.DateDepense = model.DateDepense.Date;
            entity.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            entity.Reference = string.IsNullOrWhiteSpace(model.Reference) ? null : model.Reference.Trim();
            entity.IdMoto = model.IdMoto;

            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur DB lors de l'enregistrement de la dépense");
            return (false, "Impossible d'enregistrer la dépense. Vérifiez les champs saisis.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de l'enregistrement de la dépense");
            return (false, "Une erreur inattendue est survenue.");
        }
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        try
        {
            var d = await _context.Depenses.FirstOrDefaultAsync(x => x.IdDepense == id);
            if (d == null) return (false, "Dépense introuvable.");
            _context.Depenses.Remove(d);
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la dépense {Id}", id);
            return (false, "Impossible de supprimer cette dépense.");
        }
    }
}

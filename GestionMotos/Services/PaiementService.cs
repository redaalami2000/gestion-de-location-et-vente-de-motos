using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Paiement;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class PaiementService : IPaiementService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PaiementService> _logger;

    public PaiementService(ApplicationDbContext context, ILogger<PaiementService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PaiementListViewModel> GetListAsync(PaiementListViewModel filter)
    {
        var query = _context.Paiements
            .AsNoTracking()
            .Include(p => p.Location)!.ThenInclude(l => l.Client)
            .Include(p => p.Vente)!.ThenInclude(v => v.Client)
            .AsQueryable();

        if (filter.TypePaiement.HasValue)
            query = query.Where(p => p.TypePaiement == filter.TypePaiement.Value);
        if (filter.ModePaiement.HasValue)
            query = query.Where(p => p.ModePaiement == filter.ModePaiement.Value);
        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(p =>
                (p.ReferenceTransaction != null && p.ReferenceTransaction.ToLower().Contains(r)) ||
                (p.Location != null && p.Location.Client != null && (p.Location.Client.Nom.ToLower().Contains(r) || p.Location.Client.Prenom.ToLower().Contains(r))) ||
                (p.Vente != null && p.Vente.Client != null && (p.Vente.Client.Nom.ToLower().Contains(r) || p.Vente.Client.Prenom.ToLower().Contains(r))));
        }

        filter.Paiements = await query.OrderByDescending(p => p.DatePaiement)
            .Select(p => new PaiementListItemViewModel
            {
                IdPaiement = p.IdPaiement,
                DatePaiement = p.DatePaiement,
                Source = p.IdLocation.HasValue ? "Location #" + p.IdLocation : "Vente #" + p.IdVente,
                Client = p.IdLocation.HasValue
                    ? (p.Location != null && p.Location.Client != null ? p.Location.Client.Prenom + " " + p.Location.Client.Nom : "-")
                    : (p.Vente != null && p.Vente.Client != null ? p.Vente.Client.Prenom + " " + p.Vente.Client.Nom : "-"),
                Montant = p.Montant,
                ModePaiement = p.ModePaiement,
                TypePaiement = p.TypePaiement,
                ReferenceTransaction = p.ReferenceTransaction,
                EstAnnule = p.EstAnnule
            }).ToListAsync();

        return filter;
    }

    public async Task<PaiementFormViewModel> GetForCreateAsync(int? locationId = null, int? venteId = null)
    {
        var model = new PaiementFormViewModel { IdLocation = locationId, IdVente = venteId };
        await ChargerListesAsync(model);
        if (locationId.HasValue) model.Contexte = $"Location #{locationId}";
        if (venteId.HasValue) model.Contexte = $"Vente #{venteId}";
        return model;
    }

    public async Task<(bool Success, string? Error)> CreateAsync(PaiementFormViewModel model, string userId)
    {
        if ((model.IdLocation.HasValue && model.IdVente.HasValue) || (!model.IdLocation.HasValue && !model.IdVente.HasValue))
            return (false, "Le paiement doit être lié à une location OU une vente.");
        if (model.Montant <= 0) return (false, "Le montant doit être supérieur à 0.");

        try
        {
            if (model.IdLocation.HasValue)
            {
                var location = await _context.Locations.Include(l => l.Paiements).FirstOrDefaultAsync(l => l.IdLocation == model.IdLocation.Value);
                if (location == null) return (false, "Location introuvable.");
                if (location.Statut == StatutLocation.Annulee) return (false, "Impossible d'ajouter un paiement à une location annulée.");

                var dejaPaye = location.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde || p.TypePaiement == TypePaiement.Penalite)).Sum(p => p.Montant);
                var solde = (location.MontantTotal + location.Penalite) - dejaPaye;
                if ((model.TypePaiement == TypePaiement.Avance || model.TypePaiement == TypePaiement.Solde || model.TypePaiement == TypePaiement.Penalite) && model.Montant > solde && solde >= 0)
                    return (false, $"Le montant dépasse le solde restant ({solde:N2} DH).");
            }

            if (model.IdVente.HasValue)
            {
                var vente = await _context.Ventes.Include(v => v.Paiements).FirstOrDefaultAsync(v => v.IdVente == model.IdVente.Value);
                if (vente == null) return (false, "Vente introuvable.");
                if (vente.Statut == StatutVente.Annulee) return (false, "Impossible d'ajouter un paiement à une vente annulée.");

                var dejaPaye = vente.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde)).Sum(p => p.Montant);
                var solde = vente.MontantFinal - dejaPaye;
                if ((model.TypePaiement == TypePaiement.Avance || model.TypePaiement == TypePaiement.Solde) && model.Montant > solde && solde >= 0)
                    return (false, $"Le montant dépasse le solde restant ({solde:N2} DH).");
            }

            var paiement = new Models.Paiement
            {
                IdLocation = model.IdLocation,
                IdVente = model.IdVente,
                DatePaiement = model.DatePaiement,
                Montant = model.Montant,
                ModePaiement = model.ModePaiement,
                TypePaiement = model.TypePaiement,
                ReferenceTransaction = string.IsNullOrWhiteSpace(model.ReferenceTransaction) ? null : model.ReferenceTransaction.Trim(),
                IdUtilisateur = userId,
                EstAnnule = false
            };

            _context.Paiements.Add(paiement);
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur DB lors de la création du paiement");
            return (false, "Impossible d'enregistrer le paiement. Vérifiez les données saisies.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de la création du paiement");
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement du paiement.");
        }
    }

    public async Task<(bool Success, string? Error)> AnnulerAsync(int id, string motif)
    {
        try
        {
            var paiement = await _context.Paiements.FirstOrDefaultAsync(p => p.IdPaiement == id);
            if (paiement == null) return (false, "Paiement introuvable.");
            if (paiement.EstAnnule) return (true, null);
            if (string.IsNullOrWhiteSpace(motif)) return (false, "Le motif d'annulation est obligatoire.");

            paiement.EstAnnule = true;
            paiement.MotifAnnulation = motif.Trim();
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation du paiement {Id}", id);
            return (false, "Une erreur est survenue lors de l'annulation du paiement.");
        }
    }

    private async Task ChargerListesAsync(PaiementFormViewModel model)
    {
        model.Locations = await _context.Locations.AsNoTracking().Include(l => l.Client).Include(l => l.Moto)
            .Where(l => l.Statut != StatutLocation.Annulee)
            .OrderByDescending(l => l.DateLocation)
            .Select(l => new SelectListItem { Value = l.IdLocation.ToString(), Text = $"#{l.IdLocation} - {(l.Client != null ? l.Client.Prenom + " " + l.Client.Nom : "-")} / {(l.Moto != null ? l.Moto.Marque + " " + l.Moto.Modele : "-")}" })
            .ToListAsync();

        model.Ventes = await _context.Ventes.AsNoTracking().Include(v => v.Client).Include(v => v.Moto)
            .Where(v => v.Statut != StatutVente.Annulee)
            .OrderByDescending(v => v.DateVente)
            .Select(v => new SelectListItem { Value = v.IdVente.ToString(), Text = $"#{v.IdVente} - {(v.Client != null ? v.Client.Prenom + " " + v.Client.Nom : "-")} / {(v.Moto != null ? v.Moto.Marque + " " + v.Moto.Modele : "-")}" })
            .ToListAsync();
    }
}

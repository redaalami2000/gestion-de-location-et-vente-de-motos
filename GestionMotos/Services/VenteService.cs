using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Vente;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class VenteService : IVenteService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<VenteService> _logger;

    public VenteService(ApplicationDbContext context, ILogger<VenteService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<VenteListViewModel> GetListAsync(VenteListViewModel filter)
    {
        var query = _context.Ventes
            .AsNoTracking()
            .Include(v => v.Client)
            .Include(v => v.Moto)
            .Include(v => v.Paiements)
            .AsQueryable();

        if (filter.Statut.HasValue)
            query = query.Where(v => v.Statut == filter.Statut.Value);

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(v =>
                (v.Client != null && (v.Client.Nom.ToLower().Contains(r) || v.Client.Prenom.ToLower().Contains(r) || v.Client.CIN.ToLower().Contains(r))) ||
                (v.Moto != null && (v.Moto.Marque.ToLower().Contains(r) || v.Moto.Modele.ToLower().Contains(r) || (v.Moto.Immatriculation != null && v.Moto.Immatriculation.ToLower().Contains(r)) || v.Moto.NumeroChassis.ToLower().Contains(r))));
        }

        filter.Ventes = await query
            .OrderByDescending(v => v.DateVente).ThenByDescending(v => v.IdVente)
            .Select(v => new VenteListItemViewModel
            {
                IdVente = v.IdVente,
                Client = v.Client != null ? v.Client.Prenom + " " + v.Client.Nom : "-",
                Moto = v.Moto != null ? v.Moto.Marque + " " + v.Moto.Modele : "-",
                DateVente = v.DateVente,
                MontantFinal = v.MontantFinal,
                MontantPaye = v.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde)).Sum(p => p.Montant),
                Statut = v.Statut
            })
            .ToListAsync();

        return filter;
    }

    public async Task<VenteFormViewModel> GetForCreateAsync()
    {
        var model = new VenteFormViewModel();
        await ChargerListesAsync(model);
        return model;
    }

    public async Task<(bool Success, string? Error, int? VenteId)> CreateAsync(VenteFormViewModel model)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.IdClient == model.IdClient);
            if (client == null || client.EstArchive) { await tx.RollbackAsync(); return (false, "Client introuvable ou archivé.", null); }

            var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
            if (moto == null || moto.EstArchive) { await tx.RollbackAsync(); return (false, "Moto introuvable ou archivée.", null); }
            if (moto.EstVendue) { await tx.RollbackAsync(); return (false, "Cette moto est déjà vendue.", null); }
            if (!moto.DisponibleVente) { await tx.RollbackAsync(); return (false, "Cette moto n'est pas disponible à la vente.", null); }

            var locationActive = await _context.Locations.AnyAsync(l => l.IdMoto == model.IdMoto && (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard));
            if (locationActive) { await tx.RollbackAsync(); return (false, "Impossible de vendre une moto actuellement en location.", null); }

            var venteExistante = await _context.Ventes.AnyAsync(v => v.IdMoto == model.IdMoto && (v.Statut == StatutVente.Confirmee || v.Statut == StatutVente.EnAttente));
            if (venteExistante) { await tx.RollbackAsync(); return (false, "Une vente confirmée/en attente existe déjà pour cette moto.", null); }

            var prix = model.PrixInitial > 0 ? model.PrixInitial : moto.PrixVente;
            var remise = model.Remise < 0 ? 0 : model.Remise;
            if (remise > prix) { await tx.RollbackAsync(); return (false, "La remise ne peut pas dépasser le prix.", null); }
            var montantFinal = model.MontantFinal > 0 ? model.MontantFinal : (prix - remise);
            if (montantFinal < 0) { await tx.RollbackAsync(); return (false, "Le montant final ne peut pas être négatif.", null); }

            var vente = new Models.Vente
            {
                IdClient = model.IdClient,
                IdMoto = model.IdMoto,
                DateVente = model.DateVente.Date,
                PrixInitial = prix,
                Remise = remise,
                MontantFinal = montantFinal,
                Statut = StatutVente.Confirmee
            };

            _context.Ventes.Add(vente);

            moto.EstVendue = true;
            moto.DisponibleVente = false;
            moto.DisponibleLocation = false;
            moto.StatutTechnique = StatutTechnique.Indisponible;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null, vente.IdVente);
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB lors de la création de la vente");
            return (false, "Impossible d'enregistrer la vente. Vérifiez que la moto n'a pas déjà été vendue.", null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur inattendue lors de la création de la vente");
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement de la vente.", null);
        }
    }

    public async Task<(bool Success, string? Error, int? VenteId)> CreateDemandeClientAsync(int idClient, int idMoto, string? note)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.IdClient == idClient);
            if (client == null || client.EstArchive) { await tx.RollbackAsync(); return (false, "Client introuvable ou archivé.", null); }

            var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == idMoto);
            if (moto == null || moto.EstArchive) { await tx.RollbackAsync(); return (false, "Moto introuvable ou archivée.", null); }
            if (moto.EstVendue) { await tx.RollbackAsync(); return (false, "Cette moto est déjà vendue.", null); }
            if (!moto.DisponibleVente) { await tx.RollbackAsync(); return (false, "Cette moto n'est pas disponible à la vente.", null); }

            var locationActive = await _context.Locations.AnyAsync(l => l.IdMoto == idMoto && (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard));
            if (locationActive) { await tx.RollbackAsync(); return (false, "Impossible d'acheter une moto actuellement en location.", null); }

            var venteExistante = await _context.Ventes.AnyAsync(v => v.IdMoto == idMoto && (v.Statut == StatutVente.Confirmee || v.Statut == StatutVente.EnAttente));
            if (venteExistante) { await tx.RollbackAsync(); return (false, "Une demande/vente existe déjà pour cette moto.", null); }

            var vente = new Models.Vente
            {
                IdClient = idClient,
                IdMoto = idMoto,
                DateVente = DateTime.Today,
                PrixInitial = moto.PrixVente,
                Remise = 0,
                MontantFinal = moto.PrixVente,
                Statut = StatutVente.EnAttente
            };

            _context.Ventes.Add(vente);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null, vente.IdVente);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur création demande d'achat client");
            return (false, "Impossible d'enregistrer la demande d'achat.", null);
        }
    }

    public async Task<(bool Success, string? Error)> ConfirmerAsync(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var vente = await _context.Ventes.Include(v => v.Moto).FirstOrDefaultAsync(v => v.IdVente == id);
            if (vente == null) { await tx.RollbackAsync(); return (false, "Vente introuvable."); }
            if (vente.Statut == StatutVente.Confirmee) { await tx.RollbackAsync(); return (true, null); }
            if (vente.Statut == StatutVente.Annulee) { await tx.RollbackAsync(); return (false, "Impossible de confirmer une vente annulée."); }
            if (vente.Moto == null) { await tx.RollbackAsync(); return (false, "Moto introuvable."); }
            if (vente.Moto.EstVendue) { await tx.RollbackAsync(); return (false, "Cette moto est déjà vendue."); }

            var locationActive = await _context.Locations.AnyAsync(l => l.IdMoto == vente.IdMoto && (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard));
            if (locationActive) { await tx.RollbackAsync(); return (false, "Impossible de confirmer: moto actuellement en location."); }

            vente.Statut = StatutVente.Confirmee;
            vente.Moto.EstVendue = true;
            vente.Moto.DisponibleVente = false;
            vente.Moto.DisponibleLocation = false;
            vente.Moto.StatutTechnique = StatutTechnique.Indisponible;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur confirmation vente {Id}", id);
            return (false, "Une erreur est survenue lors de la confirmation de la vente.");
        }
    }

    public async Task<VenteDetailsViewModel?> GetDetailsAsync(int id)
    {
        var v = await _context.Ventes.AsNoTracking()
            .Include(x => x.Client).Include(x => x.Moto).Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.IdVente == id);
        if (v == null) return null;

        var paiements = v.Paiements.OrderByDescending(p => p.DatePaiement).Select(p => new PaiementResumeViewModel
        {
            IdPaiement = p.IdPaiement,
            DatePaiement = p.DatePaiement,
            Montant = p.Montant,
            ModePaiement = p.ModePaiement,
            TypePaiement = p.TypePaiement,
            EstAnnule = p.EstAnnule
        }).ToList();
        var paye = paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde)).Sum(p => p.Montant);

        return new VenteDetailsViewModel
        {
            IdVente = v.IdVente,
            Client = v.Client != null ? v.Client.Prenom + " " + v.Client.Nom : "-",
            IdClient = v.IdClient,
            Moto = v.Moto != null ? $"{v.Moto.Marque} {v.Moto.Modele} ({v.Moto.NumeroChassis})" : "-",
            IdMoto = v.IdMoto,
            DateVente = v.DateVente,
            PrixInitial = v.PrixInitial,
            Remise = v.Remise,
            MontantFinal = v.MontantFinal,
            Statut = v.Statut,
            NumeroFacture = v.NumeroFacture,
            MontantPaye = paye,
            Paiements = paiements
        };
    }

    public async Task<(bool Success, string? Error)> AnnulerAsync(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var vente = await _context.Ventes.Include(v => v.Moto).FirstOrDefaultAsync(v => v.IdVente == id);
            if (vente == null) { await tx.RollbackAsync(); return (false, "Vente introuvable."); }
            if (vente.Statut == StatutVente.Annulee) { await tx.RollbackAsync(); return (true, null); }

            var hasPaiementsValides = await _context.Paiements.AnyAsync(p => p.IdVente == id && !p.EstAnnule);
            if (hasPaiementsValides) { await tx.RollbackAsync(); return (false, "Impossible d'annuler une vente avec des paiements valides. Annulez d'abord les paiements."); }

            vente.Statut = StatutVente.Annulee;
            if (vente.Moto != null)
            {
                var autreConfirmee = await _context.Ventes.AnyAsync(v => v.IdMoto == vente.IdMoto && v.IdVente != vente.IdVente && v.Statut == StatutVente.Confirmee);
                if (!autreConfirmee && !vente.Moto.EstArchive)
                {
                    vente.Moto.EstVendue = false;
                    vente.Moto.StatutTechnique = StatutTechnique.Disponible;
                    vente.Moto.DisponibleVente = true;
                    vente.Moto.DisponibleLocation = true;
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur lors de l'annulation de la vente {Id}", id);
            return (false, "Une erreur est survenue lors de l'annulation de la vente.");
        }
    }

    private async Task ChargerListesAsync(VenteFormViewModel model)
    {
        model.Clients = await _context.Clients.AsNoTracking()
            .Where(c => !c.EstArchive)
            .OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
            .Select(c => new SelectListItem { Value = c.IdClient.ToString(), Text = c.Prenom + " " + c.Nom + " (" + c.CIN + ")" })
            .ToListAsync();

        model.MotosDisponibles = await _context.Motos.AsNoTracking()
            .Where(m => !m.EstArchive && !m.EstVendue && m.DisponibleVente && m.StatutTechnique != StatutTechnique.Indisponible)
            .OrderBy(m => m.Marque).ThenBy(m => m.Modele)
            .Select(m => new SelectListItem { Value = m.IdMoto.ToString(), Text = m.Marque + " " + m.Modele + " - " + m.NumeroChassis + " (" + m.PrixVente.ToString("N2") + " DH)" })
            .ToListAsync();
    }
}

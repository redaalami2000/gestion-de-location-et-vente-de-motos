using System.Data;
using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Location;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class LocationService : ILocationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LocationService> _logger;

    public LocationService(ApplicationDbContext context, ILogger<LocationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<LocationListViewModel> GetListAsync(LocationListViewModel filter)
    {
        var query = _context.Locations
            .AsNoTracking()
            .Include(l => l.Client)
            .Include(l => l.Moto)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(l =>
                (l.Client != null && (l.Client.Nom.ToLower().Contains(r) || l.Client.Prenom.ToLower().Contains(r) || l.Client.CIN.ToLower().Contains(r))) ||
                (l.Moto != null && (l.Moto.Marque.ToLower().Contains(r) || l.Moto.Modele.ToLower().Contains(r) || l.Moto.NumeroChassis.ToLower().Contains(r))));
        }

        if (filter.Statut.HasValue)
            query = query.Where(l => l.Statut == filter.Statut.Value);
        if (filter.DateDebut.HasValue)
            query = query.Where(l => l.DateLocation >= filter.DateDebut.Value.Date);
        if (filter.DateFin.HasValue)
            query = query.Where(l => l.DateLocation <= filter.DateFin.Value.Date);

        var items = await query.OrderByDescending(l => l.DateLocation).ToListAsync();

        // Mise à jour logique d'affichage/état EnRetard (persistée de façon simple)
        var today = DateTime.Today;
        var toUpdate = new List<Models.Location>();
        foreach (var l in items.Where(x => x.Statut == StatutLocation.EnCours && x.DateRetourPrevue.Date < today))
        {
            l.Statut = StatutLocation.EnRetard;
            var tracked = await _context.Locations.FirstOrDefaultAsync(x => x.IdLocation == l.IdLocation);
            if (tracked != null && tracked.Statut == StatutLocation.EnCours)
            {
                tracked.Statut = StatutLocation.EnRetard;
                toUpdate.Add(tracked);
            }
        }
        if (toUpdate.Count > 0)
            await _context.SaveChangesAsync();

        filter.Locations = items.Select(l => new LocationListItemViewModel
        {
            IdLocation = l.IdLocation,
            Client = l.Client != null ? l.Client.NomComplet : "-",
            Moto = l.Moto != null ? l.Moto.NomComplet : "-",
            DateLocation = l.DateLocation,
            DateRetourPrevue = l.DateRetourPrevue,
            DateRetourReelle = l.DateRetourReelle,
            MontantTotal = l.MontantTotal,
            Penalite = l.Penalite,
            Statut = l.Statut
        }).ToList();

        return filter;
    }

    public async Task<LocationFormViewModel> GetForCreateAsync(int? reservationId = null)
    {
        var model = new LocationFormViewModel();
        if (reservationId.HasValue)
        {
            var reservation = await _context.Reservations.AsNoTracking().Include(r => r.Moto).FirstOrDefaultAsync(r => r.IdReservation == reservationId.Value);
            if (reservation != null && reservation.Statut == StatutReservation.Confirmee)
            {
                model.IdReservation = reservation.IdReservation;
                model.IdClient = reservation.IdClient;
                model.IdMoto = reservation.IdMoto;
                model.DateLocation = reservation.DateDebut.Date;
                model.DateRetourPrevue = reservation.DateFin.Date;
                model.PrixJournalier = reservation.Moto?.PrixLocationJour ?? 0;
                model.Caution = reservation.Moto?.Caution ?? 0;
            }
        }

        await RemplirListesAsync(model);
        Recalculer(model);
        return model;
    }

    public async Task<LocationFormViewModel?> GetForEditAsync(int id)
    {
        var l = await _context.Locations.AsNoTracking().FirstOrDefaultAsync(x => x.IdLocation == id);
        if (l == null) return null;

        var model = new LocationFormViewModel
        {
            IdLocation = l.IdLocation,
            IdReservation = l.IdReservation,
            IdClient = l.IdClient,
            IdMoto = l.IdMoto,
            DateLocation = l.DateLocation,
            DateRetourPrevue = l.DateRetourPrevue,
            PrixJournalier = l.PrixJournalier,
            Caution = l.Caution,
            MontantTotal = l.MontantTotal,
            Duree = l.Duree,
            Statut = l.Statut
        };
        await RemplirListesAsync(model);
        return model;
    }

    public async Task<LocationDetailsViewModel?> GetDetailsAsync(int id)
    {
        var l = await _context.Locations
            .AsNoTracking()
            .Include(x => x.Client)
            .Include(x => x.Moto)
            .Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.IdLocation == id);
        if (l == null) return null;

        var totalPaye = l.Paiements.Where(p => !p.EstAnnule && p.TypePaiement != TypePaiement.Remboursement && p.TypePaiement != TypePaiement.RestitutionCaution)
            .Sum(p => p.Montant);
        // Caution is tracked separately; solde location = MontantTotal + Penalite - paiements (hors caution/restitution/remboursement)
        var paiementsLocation = l.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde || p.TypePaiement == TypePaiement.Penalite)).Sum(p => p.Montant);

        return new LocationDetailsViewModel
        {
            IdLocation = l.IdLocation,
            Client = l.Client?.NomComplet ?? "-",
            IdClient = l.IdClient,
            Moto = l.Moto?.NomComplet ?? "-",
            IdMoto = l.IdMoto,
            IdReservation = l.IdReservation,
            DateLocation = l.DateLocation,
            DateRetourPrevue = l.DateRetourPrevue,
            DateRetourReelle = l.DateRetourReelle,
            Duree = l.Duree,
            PrixJournalier = l.PrixJournalier,
            Caution = l.Caution,
            MontantTotal = l.MontantTotal,
            Penalite = l.Penalite,
            Statut = l.Statut,
            TotalPaye = paiementsLocation,
            Solde = (l.MontantTotal + l.Penalite) - paiementsLocation
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(LocationFormViewModel model)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
        var validation = await ValiderAsync(model);
        if (validation != null) { await tx.RollbackAsync(); return (false, validation); }

        var moto = await _context.Motos.FirstAsync(m => m.IdMoto == model.IdMoto);
        Recalculer(model, moto);

        Reservation? reservation = null;
        if (model.IdReservation.HasValue)
        {
            reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.IdReservation == model.IdReservation.Value);
            if (reservation == null || reservation.Statut != StatutReservation.Confirmee)
            {
                await tx.RollbackAsync();
                return (false, "La réservation sélectionnée n'est pas valide ou n'est pas confirmée.");
            }
            if (reservation.IdClient != model.IdClient || reservation.IdMoto != model.IdMoto)
            {
                await tx.RollbackAsync();
                return (false, "La réservation ne correspond pas au client/moto sélectionnés.");
            }
        }

        var location = new Models.Location
        {
            IdClient = model.IdClient,
            IdMoto = model.IdMoto,
            IdReservation = model.IdReservation,
            DateLocation = model.DateLocation.Date,
            DateRetourPrevue = model.DateRetourPrevue.Date,
            Duree = model.Duree,
            PrixJournalier = model.PrixJournalier,
            Caution = model.Caution,
            MontantTotal = model.MontantTotal,
            Penalite = 0,
            Statut = StatutLocation.EnCours
        };

        _context.Locations.Add(location);

        if (reservation != null)
        {
            reservation.Statut = StatutReservation.ConvertieEnLocation;
        }

        // Marquer la moto comme non disponible à la location pendant la période active (simple indicateur)
        moto.DisponibleLocation = false;

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB création location");
            return (false, "Impossible d'enregistrer la location. Vérifiez les données saisies.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur création location");
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement de la location.");
        }
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(LocationFormViewModel model)
    {
        if (!model.IdLocation.HasValue) return (false, "Location introuvable.");

        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
        var location = await _context.Locations.Include(l => l.Moto).FirstOrDefaultAsync(l => l.IdLocation == model.IdLocation.Value);
        if (location == null) { await tx.RollbackAsync(); return (false, "Location introuvable."); }
        if (location.Statut == StatutLocation.Terminee || location.Statut == StatutLocation.Annulee)
        {
            await tx.RollbackAsync();
            return (false, "Une location terminée ou annulée ne peut pas être modifiée.");
        }

        var validation = await ValiderAsync(model, location.IdLocation);
        if (validation != null) { await tx.RollbackAsync(); return (false, validation); }

        var moto = await _context.Motos.FirstAsync(m => m.IdMoto == model.IdMoto);
        Recalculer(model, moto);

        location.IdClient = model.IdClient;
        location.IdMoto = model.IdMoto;
        location.DateLocation = model.DateLocation.Date;
        location.DateRetourPrevue = model.DateRetourPrevue.Date;
        location.Duree = model.Duree;
        location.PrixJournalier = model.PrixJournalier;
        location.Caution = model.Caution;
        location.MontantTotal = model.MontantTotal;

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await tx.RollbackAsync();
            _logger.LogWarning(ex, "Concurrence modification location {Id}", model.IdLocation);
            return (false, "La location a été modifiée par un autre utilisateur. Rechargez puis réessayez.");
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB modification location {Id}", model.IdLocation);
            return (false, "Impossible d'enregistrer la modification de la location.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur modification location {Id}", model.IdLocation);
            return (false, "Une erreur inattendue est survenue.");
        }
    }

    public async Task<(bool Success, string? Error)> AnnulerAsync(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
        var location = await _context.Locations.Include(l => l.Paiements).Include(l => l.Moto).FirstOrDefaultAsync(l => l.IdLocation == id);
        if (location == null) { await tx.RollbackAsync(); return (false, "Location introuvable."); }
        if (location.Statut == StatutLocation.Terminee) { await tx.RollbackAsync(); return (false, "Impossible d'annuler une location terminée."); }
        if (location.Statut == StatutLocation.Annulee) { await tx.RollbackAsync(); return (true, null); }

        var hasNonAnnulePaiement = location.Paiements.Any(p => !p.EstAnnule && p.TypePaiement != TypePaiement.Caution);
        // On autorise annulation mais on garde trace; les paiements restent traçables.
        location.Statut = StatutLocation.Annulee;

        if (location.Moto != null && !location.Moto.EstVendue && !location.Moto.EstArchive && location.Moto.StatutTechnique == StatutTechnique.Disponible)
        {
            // Remettre disponible si aucune autre location active
            var autreActive = await _context.Locations.AnyAsync(x => x.IdMoto == location.IdMoto && x.IdLocation != location.IdLocation && (x.Statut == StatutLocation.EnCours || x.Statut == StatutLocation.EnRetard));
            if (!autreActive) location.Moto.DisponibleLocation = true;
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur annulation location {Id}", id);
            return (false, "Une erreur est survenue lors de l'annulation de la location.");
        }
    }

    private async Task RemplirListesAsync(LocationFormViewModel model)
    {
        model.Clients = await _context.Clients.AsNoTracking().Where(c => !c.EstArchive)
            .OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
            .Select(c => new SelectListItem { Value = c.IdClient.ToString(), Text = c.Prenom + " " + c.Nom + " (" + c.CIN + ")" })
            .ToListAsync();

        model.Motos = await _context.Motos.AsNoTracking()
            .Where(m => !m.EstArchive && !m.EstVendue && m.StatutTechnique != StatutTechnique.EnMaintenance)
            .OrderBy(m => m.Marque).ThenBy(m => m.Modele)
            .Select(m => new SelectListItem { Value = m.IdMoto.ToString(), Text = m.Marque + " " + m.Modele + " - " + (m.Immatriculation ?? m.NumeroChassis) })
            .ToListAsync();

        model.ReservationsConfirmees = await _context.Reservations.AsNoTracking()
            .Include(r => r.Client).Include(r => r.Moto)
            .Where(r => r.Statut == StatutReservation.Confirmee)
            .OrderByDescending(r => r.DateReservation)
            .Select(r => new SelectListItem
            {
                Value = r.IdReservation.ToString(),
                Text = "#" + r.IdReservation + " - " + (r.Client != null ? r.Client.Prenom + " " + r.Client.Nom : "") + " / " + (r.Moto != null ? r.Moto.Marque + " " + r.Moto.Modele : "")
            })
            .ToListAsync();
    }

    private async Task<string?> ValiderAsync(LocationFormViewModel model, int? locationIdExclue = null)
    {
        if (model.DateRetourPrevue.Date <= model.DateLocation.Date)
            return "La date de retour prévue doit être postérieure à la date de départ.";

        var client = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.IdClient == model.IdClient);
        if (client == null || client.EstArchive) return "Client invalide ou archivé.";

        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
        if (moto == null || moto.EstArchive) return "Moto invalide ou archivée.";
        if (moto.EstVendue) return "Une moto vendue ne peut pas être louée.";
        if (moto.StatutTechnique == StatutTechnique.EnMaintenance) return "Une moto en maintenance ne peut pas être louée.";
        if (model.PrixJournalier < 0 || model.Caution < 0) return "Les montants ne peuvent pas être négatifs.";

        var conflitLocation = await _context.Locations.AnyAsync(l =>
            l.IdMoto == model.IdMoto &&
            (!locationIdExclue.HasValue || l.IdLocation != locationIdExclue.Value) &&
            (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard) &&
            model.DateLocation.Date <= l.DateRetourPrevue.Date && model.DateRetourPrevue.Date >= l.DateLocation.Date);
        if (conflitLocation)
            return "La moto a déjà une location active sur cette période.";

        // Vérifier conflit réservation (sauf la réservation liée)
        var conflitReservation = await _context.Reservations.AnyAsync(r =>
            r.IdMoto == model.IdMoto &&
            (r.Statut == StatutReservation.EnAttente || r.Statut == StatutReservation.Confirmee) &&
            (!model.IdReservation.HasValue || r.IdReservation != model.IdReservation.Value) &&
            model.DateLocation.Date <= r.DateFin.Date && model.DateRetourPrevue.Date >= r.DateDebut.Date);
        if (conflitReservation)
            return "La moto est réservée sur cette période.";

        return null;
    }

    private static void Recalculer(LocationFormViewModel model, Moto? moto = null)
    {
        if (model.PrixJournalier <= 0 && moto != null)
            model.PrixJournalier = moto.PrixLocationJour;
        if (model.Caution <= 0 && moto != null)
            model.Caution = moto.Caution;

        var jours = (model.DateRetourPrevue.Date - model.DateLocation.Date).Days;
        model.Duree = jours < 1 ? 1 : jours;
        model.MontantTotal = model.PrixJournalier * model.Duree;
    }
}

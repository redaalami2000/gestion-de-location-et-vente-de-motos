using System.Data;
using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Reservation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(ApplicationDbContext context, ILogger<ReservationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ReservationListViewModel> GetListAsync(ReservationListViewModel filter)
    {
        var query = _context.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Moto)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(x =>
                (x.Client != null && (x.Client.Nom.ToLower().Contains(r) || x.Client.Prenom.ToLower().Contains(r) || x.Client.CIN.ToLower().Contains(r))) ||
                (x.Moto != null && (x.Moto.Marque.ToLower().Contains(r) || x.Moto.Modele.ToLower().Contains(r) || x.Moto.NumeroChassis.ToLower().Contains(r))));
        }

        if (filter.Statut.HasValue)
            query = query.Where(x => x.Statut == filter.Statut.Value);

        if (filter.DateDebut.HasValue)
            query = query.Where(x => x.DateDebut >= filter.DateDebut.Value.Date);

        if (filter.DateFin.HasValue)
            query = query.Where(x => x.DateFin <= filter.DateFin.Value.Date);

        var items = await query.OrderByDescending(x => x.DateReservation).ToListAsync();

        var today = DateTime.Today;
        var expired = items.Where(x => (x.Statut == StatutReservation.EnAttente || x.Statut == StatutReservation.Confirmee) && x.DateFin.Date < today).ToList();
        foreach (var item in expired) item.Statut = StatutReservation.Expiree;
        if (expired.Count > 0)
        {
            try
            {
                foreach (var item in expired)
                {
                    var tracked = await _context.Reservations.FirstOrDefaultAsync(r => r.IdReservation == item.IdReservation);
                    if (tracked != null && (tracked.Statut == StatutReservation.EnAttente || tracked.Statut == StatutReservation.Confirmee) && tracked.DateFin.Date < today)
                        tracked.Statut = StatutReservation.Expiree;
                }
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Impossible de mettre à jour les réservations expirées.");
            }
        }

        filter.Reservations = items.Select(x => new ReservationListItemViewModel
        {
            IdReservation = x.IdReservation,
            Client = x.Client != null ? x.Client.NomComplet : "-",
            Moto = x.Moto != null ? x.Moto.NomComplet : "-",
            DateDebut = x.DateDebut,
            DateFin = x.DateFin,
            DateReservation = x.DateReservation,
            MontantEstime = x.MontantEstime,
            Statut = x.Statut,
            IdClient = x.IdClient,
            IdMoto = x.IdMoto
        }).ToList();

        return filter;
    }

    public async Task<ReservationFormViewModel?> GetForCreateAsync()
    {
        var model = new ReservationFormViewModel();
        return await RemplirListesAsync(model);
    }

    public async Task<ReservationFormViewModel?> GetForEditAsync(int id)
    {
        var reservation = await _context.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.IdReservation == id);
        if (reservation == null) return null;
        var model = new ReservationFormViewModel
        {
            IdReservation = reservation.IdReservation,
            IdClient = reservation.IdClient,
            IdMoto = reservation.IdMoto,
            DateDebut = reservation.DateDebut,
            DateFin = reservation.DateFin,
            MontantEstime = reservation.MontantEstime,
            Statut = reservation.Statut
        };
        return await RemplirListesAsync(model);
    }

    public async Task<(bool Success, string? Error)> CreateAsync(ReservationFormViewModel model)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var validation = await ValiderAsync(model);
            if (validation != null) { await tx.RollbackAsync(); return (false, validation); }
            var moto = await _context.Motos.FirstAsync(m => m.IdMoto == model.IdMoto);
            var montant = CalculerMontant(moto.PrixLocationJour, model.DateDebut, model.DateFin);
            var reservation = new Reservation
            {
                IdClient = model.IdClient,
                IdMoto = model.IdMoto,
                DateDebut = model.DateDebut.Date,
                DateFin = model.DateFin.Date,
                DateReservation = DateTime.Now,
                MontantEstime = montant,
                Statut = StatutReservation.EnAttente
            };
            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB création réservation");
            return (false, "Impossible d'enregistrer la réservation. Vérifiez les données saisies.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur création réservation");
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement de la réservation.");
        }
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(ReservationFormViewModel model)
    {
        if (!model.IdReservation.HasValue) return (false, "Réservation introuvable.");
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.IdReservation == model.IdReservation.Value);
            if (reservation == null) { await tx.RollbackAsync(); return (false, "Réservation introuvable."); }
            if (reservation.Statut is StatutReservation.Annulee or StatutReservation.ConvertieEnLocation or StatutReservation.Expiree)
            { await tx.RollbackAsync(); return (false, "Cette réservation ne peut plus être modifiée."); }

            var validation = await ValiderAsync(model, reservation.IdReservation);
            if (validation != null) { await tx.RollbackAsync(); return (false, validation); }

            var moto = await _context.Motos.FirstAsync(m => m.IdMoto == model.IdMoto);
            reservation.IdClient = model.IdClient;
            reservation.IdMoto = model.IdMoto;
            reservation.DateDebut = model.DateDebut.Date;
            reservation.DateFin = model.DateFin.Date;
            reservation.MontantEstime = CalculerMontant(moto.PrixLocationJour, model.DateDebut, model.DateFin);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await tx.RollbackAsync();
            _logger.LogWarning(ex, "Concurrence réservation {Id}", model.IdReservation);
            return (false, "La réservation a été modifiée par un autre utilisateur. Rechargez puis réessayez.");
        }
        catch (DbUpdateException ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur DB modification réservation {Id}", model.IdReservation);
            return (false, "Impossible d'enregistrer la modification.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur modification réservation {Id}", model.IdReservation);
            return (false, "Une erreur inattendue est survenue.");
        }
    }

    public async Task<(bool Success, string? Error)> ConfirmerAsync(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var reservation = await _context.Reservations.Include(r => r.Moto).FirstOrDefaultAsync(r => r.IdReservation == id);
            if (reservation == null) { await tx.RollbackAsync(); return (false, "Réservation introuvable."); }
            if (reservation.Statut != StatutReservation.EnAttente) { await tx.RollbackAsync(); return (false, "Seule une réservation en attente peut être confirmée."); }
            var conflict = await ExisteConflitAsync(reservation.IdMoto, reservation.DateDebut, reservation.DateFin, reservation.IdReservation);
            if (conflict) { await tx.RollbackAsync(); return (false, "La moto n'est plus disponible sur cette période."); }
            if (reservation.Moto == null || reservation.Moto.EstVendue || reservation.Moto.EstArchive || reservation.Moto.StatutTechnique == StatutTechnique.EnMaintenance)
            { await tx.RollbackAsync(); return (false, "La moto n'est pas disponible."); }
            reservation.Statut = StatutReservation.Confirmee;
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            _logger.LogError(ex, "Erreur confirmation réservation {Id}", id);
            return (false, "Une erreur est survenue lors de la confirmation.");
        }
    }

    public async Task<(bool Success, string? Error)> AnnulerAsync(int id)
    {
        try
        {
            var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.IdReservation == id);
            if (reservation == null) return (false, "Réservation introuvable.");
            if (reservation.Statut == StatutReservation.ConvertieEnLocation) return (false, "Une réservation convertie en location ne peut pas être annulée.");
            if (reservation.Statut == StatutReservation.Annulee) return (true, null);
            reservation.Statut = StatutReservation.Annulee;
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur annulation réservation {Id}", id);
            return (false, "Une erreur est survenue lors de l'annulation.");
        }
    }

    public async Task<ReservationFormViewModel> RemplirListesAsync(ReservationFormViewModel model)
    {
        model.Clients = await _context.Clients.AsNoTracking().Where(c => !c.EstArchive)
            .OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
            .Select(c => new SelectListItem { Value = c.IdClient.ToString(), Text = c.Prenom + " " + c.Nom + " (" + c.CIN + ")" })
            .ToListAsync();
        model.Motos = await _context.Motos.AsNoTracking()
            .Where(m => !m.EstArchive && !m.EstVendue && m.StatutTechnique != StatutTechnique.EnMaintenance)
            .OrderBy(m => m.Marque).ThenBy(m => m.Modele)
            .Select(m => new SelectListItem { Value = m.IdMoto.ToString(), Text = m.Marque + " " + m.Modele + " - " + (m.Immatriculation ?? m.NumeroChassis) + " (" + m.PrixLocationJour.ToString("N2") + " DH/j)" })
            .ToListAsync();
        return model;
    }

    private async Task<string?> ValiderAsync(ReservationFormViewModel model, int? reservationIdExclue = null)
    {
        if (model.DateFin.Date <= model.DateDebut.Date) return "La date de fin doit être postérieure à la date de début.";
        var client = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.IdClient == model.IdClient);
        if (client == null || client.EstArchive) return "Client invalide ou archivé.";
        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
        if (moto == null || moto.EstArchive) return "Moto invalide ou archivée.";
        if (moto.EstVendue) return "Une moto vendue ne peut pas être réservée.";
        if (moto.StatutTechnique == StatutTechnique.EnMaintenance) return "Une moto en maintenance ne peut pas être réservée.";
        if (!moto.DisponibleLocation) return "Cette moto n'est pas disponible à la location.";
        var conflit = await ExisteConflitAsync(model.IdMoto, model.DateDebut.Date, model.DateFin.Date, reservationIdExclue);
        if (conflit) return "La moto n'est pas disponible sur la période demandée (conflit avec une réservation ou une location).";
        return null;
    }

    private async Task<bool> ExisteConflitAsync(int idMoto, DateTime debut, DateTime fin, int? reservationIdExclue = null)
    {
        var conflitReservation = await _context.Reservations.AnyAsync(r =>
            r.IdMoto == idMoto && (!reservationIdExclue.HasValue || r.IdReservation != reservationIdExclue.Value) &&
            (r.Statut == StatutReservation.EnAttente || r.Statut == StatutReservation.Confirmee) &&
            debut <= r.DateFin.Date && fin >= r.DateDebut.Date);
        if (conflitReservation) return true;
        var conflitLocation = await _context.Locations.AnyAsync(l =>
            l.IdMoto == idMoto && (l.Statut == StatutLocation.EnCours || l.Statut == StatutLocation.EnRetard) &&
            debut <= l.DateRetourPrevue.Date && fin >= l.DateLocation.Date);
        return conflitLocation;
    }

    private static decimal CalculerMontant(decimal prixJour, DateTime debut, DateTime fin)
    {
        var jours = (fin.Date - debut.Date).Days;
        if (jours < 1) jours = 1;
        return prixJour * jours;
    }
}

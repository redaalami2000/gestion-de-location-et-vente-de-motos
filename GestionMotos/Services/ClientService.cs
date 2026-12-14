using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Client;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class ClientService : IClientService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ClientService> _logger;

    public ClientService(ApplicationDbContext context, ILogger<ClientService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ClientListViewModel> GetListAsync(ClientListViewModel filter)
    {
        var query = _context.Clients.AsNoTracking().AsQueryable();
        query = filter.AfficherArchives ? query.Where(c => c.EstArchive) : query.Where(c => !c.EstArchive);

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(c =>
                c.Nom.ToLower().Contains(r) ||
                c.Prenom.ToLower().Contains(r) ||
                c.CIN.ToLower().Contains(r) ||
                c.Telephone.ToLower().Contains(r));
        }

        filter.Clients = await query
            .OrderByDescending(c => c.DateInscription)
            .Select(c => new ClientListItemViewModel
            {
                IdClient = c.IdClient,
                NomComplet = c.Prenom + " " + c.Nom,
                CIN = c.CIN,
                Telephone = c.Telephone,
                Email = c.Email,
                DateInscription = c.DateInscription,
                EstArchive = c.EstArchive,
                NbLocations = c.Locations.Count,
                NbVentes = c.Ventes.Count
            })
            .ToListAsync();

        return filter;
    }

    public async Task<ClientFormViewModel?> GetForEditAsync(int id)
    {
        var c = await _context.Clients.AsNoTracking().FirstOrDefaultAsync(x => x.IdClient == id);
        if (c == null) return null;
        return new ClientFormViewModel
        {
            IdClient = c.IdClient,
            Nom = c.Nom,
            Prenom = c.Prenom,
            CIN = c.CIN,
            Telephone = c.Telephone,
            Email = c.Email,
            Adresse = c.Adresse,
            NumeroPermis = c.NumeroPermis,
            CategoriePermis = c.CategoriePermis,
            DateExpirationPermis = c.DateExpirationPermis
        };
    }

    public async Task<ClientDetailsViewModel?> GetDetailsAsync(int id)
    {
        var c = await _context.Clients
            .AsNoTracking()
            .Include(x => x.Locations).ThenInclude(l => l.Moto)
            .Include(x => x.Ventes).ThenInclude(v => v.Moto)
            .Include(x => x.Locations).ThenInclude(l => l.Paiements)
            .Include(x => x.Ventes).ThenInclude(v => v.Paiements)
            .FirstOrDefaultAsync(x => x.IdClient == id);

        if (c == null) return null;

        var paiements = new List<ClientPaiementItem>();
        foreach (var l in c.Locations)
        {
            foreach (var p in l.Paiements)
            {
                paiements.Add(new ClientPaiementItem
                {
                    IdPaiement = p.IdPaiement,
                    DatePaiement = p.DatePaiement,
                    Montant = p.Montant,
                    ModePaiement = p.ModePaiement,
                    TypePaiement = p.TypePaiement,
                    Source = $"Location #{l.IdLocation}"
                });
            }
        }
        foreach (var v in c.Ventes)
        {
            foreach (var p in v.Paiements)
            {
                paiements.Add(new ClientPaiementItem
                {
                    IdPaiement = p.IdPaiement,
                    DatePaiement = p.DatePaiement,
                    Montant = p.Montant,
                    ModePaiement = p.ModePaiement,
                    TypePaiement = p.TypePaiement,
                    Source = $"Vente #{v.IdVente}"
                });
            }
        }

        return new ClientDetailsViewModel
        {
            IdClient = c.IdClient,
            Nom = c.Nom,
            Prenom = c.Prenom,
            CIN = c.CIN,
            Telephone = c.Telephone,
            Email = c.Email,
            Adresse = c.Adresse,
            DateInscription = c.DateInscription,
            NumeroPermis = c.NumeroPermis,
            CategoriePermis = c.CategoriePermis,
            DateExpirationPermis = c.DateExpirationPermis,
            EstArchive = c.EstArchive,
            Locations = c.Locations.OrderByDescending(l => l.DateLocation).Select(l => new ClientLocationItem
            {
                IdLocation = l.IdLocation,
                Moto = l.Moto != null ? l.Moto.NomComplet : "-",
                DateLocation = l.DateLocation,
                DateRetourPrevue = l.DateRetourPrevue,
                MontantTotal = l.MontantTotal,
                Statut = l.Statut
            }).ToList(),
            Ventes = c.Ventes.OrderByDescending(v => v.DateVente).Select(v => new ClientVenteItem
            {
                IdVente = v.IdVente,
                Moto = v.Moto != null ? v.Moto.NomComplet : "-",
                DateVente = v.DateVente,
                MontantFinal = v.MontantFinal,
                Statut = v.Statut
            }).ToList(),
            Paiements = paiements.OrderByDescending(p => p.DatePaiement).ToList()
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(ClientFormViewModel model)
    {
        try
        {
            var cin = (model.CIN ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cin))
                return (false, "Le CIN est obligatoire.");

            var exists = await _context.Clients.AnyAsync(c => c.CIN.ToUpper() == cin);
            if (exists) return (false, "Un client avec ce CIN existe déjà.");

            var client = new Client();
            Appliquer(client, model, cin);
            client.DateInscription = DateTime.Now;
            _context.Clients.Add(client);
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du client");
            return (false, "Impossible d'enregistrer le client. Vérifiez que le CIN est unique et que les champs sont valides.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de la création du client");
            return (false, "Une erreur inattendue est survenue lors de l'enregistrement du client.");
        }
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(ClientFormViewModel model)
    {
        if (!model.IdClient.HasValue) return (false, "Identifiant client manquant.");
        try
        {
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.IdClient == model.IdClient.Value);
            if (client == null) return (false, "Client introuvable.");

            var cin = (model.CIN ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cin))
                return (false, "Le CIN est obligatoire.");

            var exists = await _context.Clients.AnyAsync(c => c.CIN.ToUpper() == cin && c.IdClient != client.IdClient);
            if (exists) return (false, "Un autre client avec ce CIN existe déjà.");

            Appliquer(client, model, cin);
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrence lors de la mise à jour du client {Id}", model.IdClient);
            return (false, "Le client a été modifié par un autre utilisateur. Rechargez la page puis réessayez.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du client {Id}", model.IdClient);
            return (false, "Impossible d'enregistrer les modifications. Vérifiez que le CIN est unique et que les champs sont valides.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de la mise à jour du client {Id}", model.IdClient);
            return (false, "Une erreur inattendue est survenue lors de la modification du client.");
        }
    }

    public async Task<(bool Success, string? Error)> ArchiverAsync(int id)
    {
        try
        {
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.IdClient == id);
            if (client == null) return (false, "Client introuvable.");

            var hasLocationEnCours = await _context.Locations.AnyAsync(l => l.IdClient == id && l.Statut == StatutLocation.EnCours);
            if (hasLocationEnCours) return (false, "Impossible d'archiver un client ayant une location en cours.");

            client.EstArchive = true;
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'archivage du client {Id}", id);
            return (false, "Une erreur est survenue lors de l'archivage du client.");
        }
    }

    public async Task<(bool Success, string? Error)> RestaurerAsync(int id)
    {
        try
        {
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.IdClient == id);
            if (client == null) return (false, "Client introuvable.");
            client.EstArchive = false;
            await _context.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration du client {Id}", id);
            return (false, "Une erreur est survenue lors de la restauration du client.");
        }
    }

    private static void Appliquer(Client client, ClientFormViewModel model, string cin)
    {
        client.Nom = (model.Nom ?? string.Empty).Trim();
        client.Prenom = (model.Prenom ?? string.Empty).Trim();
        client.CIN = cin;
        client.Telephone = (model.Telephone ?? string.Empty).Trim();
        client.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        client.Adresse = string.IsNullOrWhiteSpace(model.Adresse) ? null : model.Adresse.Trim();
        client.NumeroPermis = string.IsNullOrWhiteSpace(model.NumeroPermis) ? null : model.NumeroPermis.Trim();
        client.CategoriePermis = string.IsNullOrWhiteSpace(model.CategoriePermis) ? null : model.CategoriePermis.Trim();
        client.DateExpirationPermis = model.DateExpirationPermis;
    }
}

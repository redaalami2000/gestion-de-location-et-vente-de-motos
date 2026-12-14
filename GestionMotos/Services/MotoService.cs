using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Moto;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Services;

public class MotoService : IMotoService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<MotoService> _logger;
    private static readonly string[] ExtensionsAutorisees = [".jpg", ".jpeg", ".png", ".webp"];
    private const long TailleMaxImage = 2 * 1024 * 1024; // 2 Mo

    public MotoService(ApplicationDbContext context, IWebHostEnvironment env, ILogger<MotoService> logger)
    {
        _context = context;
        _env = env;
        _logger = logger;
    }

    public async Task<MotoListViewModel> GetListAsync(MotoListViewModel filter)
    {
        var query = _context.Motos.AsNoTracking().AsQueryable();

        if (!filter.AfficherArchives)
            query = query.Where(m => !m.EstArchive);
        else
            query = query.Where(m => m.EstArchive);

        if (!string.IsNullOrWhiteSpace(filter.Recherche))
        {
            var r = filter.Recherche.Trim().ToLower();
            query = query.Where(m =>
                m.Marque.ToLower().Contains(r) ||
                m.Modele.ToLower().Contains(r) ||
                (m.Immatriculation != null && m.Immatriculation.ToLower().Contains(r)) ||
                m.NumeroChassis.ToLower().Contains(r));
        }

        if (filter.DisponibleLocation.HasValue)
            query = query.Where(m => m.DisponibleLocation == filter.DisponibleLocation.Value);

        if (filter.DisponibleVente.HasValue)
            query = query.Where(m => m.DisponibleVente == filter.DisponibleVente.Value);

        if (filter.StatutTechnique.HasValue)
            query = query.Where(m => m.StatutTechnique == filter.StatutTechnique.Value);

        filter.Motos = await query
            .OrderByDescending(m => m.DateAjout)
            .Select(m => new MotoListItemViewModel
            {
                IdMoto = m.IdMoto,
                Marque = m.Marque,
                Modele = m.Modele,
                Cylindree = m.Cylindree,
                Immatriculation = m.Immatriculation,
                NumeroChassis = m.NumeroChassis,
                Annee = m.Annee,
                PrixLocationJour = m.PrixLocationJour,
                PrixVente = m.PrixVente,
                DisponibleLocation = m.DisponibleLocation,
                DisponibleVente = m.DisponibleVente,
                StatutTechnique = m.StatutTechnique,
                EstVendue = m.EstVendue,
                EstArchive = m.EstArchive,
                ImagePath = m.ImagePath
            })
            .ToListAsync();

        return filter;
    }

    public async Task<MotoFormViewModel?> GetForEditAsync(int id)
    {
        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == id);
        if (moto == null) return null;

        return new MotoFormViewModel
        {
            IdMoto = moto.IdMoto,
            Marque = moto.Marque,
            Modele = moto.Modele,
            Cylindree = moto.Cylindree,
            Annee = moto.Annee,
            Couleur = moto.Couleur,
            Immatriculation = moto.Immatriculation,
            NumeroChassis = moto.NumeroChassis,
            Kilometrage = moto.Kilometrage,
            PrixAchat = moto.PrixAchat,
            PrixVente = moto.PrixVente,
            PrixLocationJour = moto.PrixLocationJour,
            Caution = moto.Caution,
            DisponibleLocation = moto.DisponibleLocation,
            DisponibleVente = moto.DisponibleVente,
            StatutTechnique = moto.StatutTechnique,
            ImagePathExistante = moto.ImagePath,
            EstVendue = moto.EstVendue
        };
    }

    public async Task<MotoDetailsViewModel?> GetDetailsAsync(int id)
    {
        var moto = await _context.Motos
            .AsNoTracking()
            .Include(m => m.Locations).ThenInclude(l => l.Client)
            .Include(m => m.Maintenances)
            .Include(m => m.Ventes).ThenInclude(v => v.Client)
            .FirstOrDefaultAsync(m => m.IdMoto == id);

        if (moto == null) return null;

        return new MotoDetailsViewModel
        {
            IdMoto = moto.IdMoto,
            Marque = moto.Marque,
            Modele = moto.Modele,
            Cylindree = moto.Cylindree,
            Annee = moto.Annee,
            Couleur = moto.Couleur,
            Immatriculation = moto.Immatriculation,
            NumeroChassis = moto.NumeroChassis,
            Kilometrage = moto.Kilometrage,
            PrixAchat = moto.PrixAchat,
            PrixVente = moto.PrixVente,
            PrixLocationJour = moto.PrixLocationJour,
            Caution = moto.Caution,
            ImagePath = moto.ImagePath,
            DisponibleLocation = moto.DisponibleLocation,
            DisponibleVente = moto.DisponibleVente,
            StatutTechnique = moto.StatutTechnique,
            EstVendue = moto.EstVendue,
            EstArchive = moto.EstArchive,
            DateAjout = moto.DateAjout,
            Locations = moto.Locations
                .OrderByDescending(l => l.DateLocation)
                .Select(l => new LocationHistoriqueItem
                {
                    IdLocation = l.IdLocation,
                    Client = l.Client != null ? l.Client.NomComplet : "-",
                    DateLocation = l.DateLocation,
                    DateRetourPrevue = l.DateRetourPrevue,
                    DateRetourReelle = l.DateRetourReelle,
                    MontantTotal = l.MontantTotal,
                    Statut = l.Statut
                }).ToList(),
            Maintenances = moto.Maintenances
                .OrderByDescending(m => m.DateDebut)
                .Select(m => new MaintenanceHistoriqueItem
                {
                    IdMaintenance = m.IdMaintenance,
                    TypeIntervention = m.TypeIntervention,
                    DateDebut = m.DateDebut,
                    DateFin = m.DateFin,
                    Cout = m.Cout,
                    Statut = m.Statut
                }).ToList(),
            Vente = moto.Ventes.OrderByDescending(v => v.DateVente).Select(v => new VenteHistoriqueItem
            {
                IdVente = v.IdVente,
                Client = v.Client != null ? v.Client.NomComplet : "-",
                DateVente = v.DateVente,
                MontantFinal = v.MontantFinal,
                Statut = v.Statut
            }).FirstOrDefault()
        };
    }

    public async Task<(bool Success, string? Error)> CreateAsync(MotoFormViewModel model)
    {
        var validation = await ValiderUniciteAsync(model);
        if (validation != null) return (false, validation);

        var imageError = ValiderImage(model.ImageFile);
        if (imageError != null) return (false, imageError);

        var moto = new Moto();
        AppliquerForm(moto, model);
        moto.DateAjout = DateTime.Now;

        if (model.ImageFile != null)
            moto.ImagePath = await EnregistrerImageAsync(model.ImageFile);

        _context.Motos.Add(moto);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la moto");
            return (false, "Erreur lors de l'enregistrement. Vérifiez les champs (unicité chassis/immatriculation, valeurs).");
        }
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(MotoFormViewModel model)
    {
        if (!model.IdMoto.HasValue) return (false, "Identifiant moto manquant.");

        var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto.Value);
        if (moto == null) return (false, "Moto introuvable.");

        if (moto.EstVendue)
        {
            // Une moto vendue ne peut plus être remise en vente/location de façon incohérente
            model.DisponibleLocation = false;
            model.DisponibleVente = false;
        }

        var validation = await ValiderUniciteAsync(model, moto.IdMoto);
        if (validation != null) return (false, validation);

        var imageError = ValiderImage(model.ImageFile);
        if (imageError != null) return (false, imageError);

        AppliquerForm(moto, model);

        if (model.ImageFile != null)
        {
            SupprimerImagePhysique(moto.ImagePath);
            moto.ImagePath = await EnregistrerImageAsync(model.ImageFile);
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "La moto a été modifiée par un autre utilisateur. Rechargez la page puis réessayez.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la moto {Id}", model.IdMoto);
            return (false, "Erreur lors de l'enregistrement. Vérifiez les champs (unicité chassis/immatriculation, valeurs).");
        }
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ArchiverAsync(int id)
    {
        var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == id);
        if (moto == null) return (false, "Moto introuvable.");
        if (moto.EstArchive) return (true, null);

        var hasLocationEnCours = await _context.Locations.AnyAsync(l => l.IdMoto == id && l.Statut == StatutLocation.EnCours);
        if (hasLocationEnCours)
            return (false, "Impossible d'archiver une moto ayant une location en cours.");

        moto.EstArchive = true;
        moto.DisponibleLocation = false;
        moto.DisponibleVente = false;
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RestaurerAsync(int id)
    {
        var moto = await _context.Motos.FirstOrDefaultAsync(m => m.IdMoto == id);
        if (moto == null) return (false, "Moto introuvable.");
        moto.EstArchive = false;
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private static void AppliquerForm(Moto moto, MotoFormViewModel model)
    {
        moto.Marque = model.Marque.Trim();
        moto.Modele = model.Modele.Trim();
        moto.Cylindree = model.Cylindree;
        moto.Annee = model.Annee;
        moto.Couleur = model.Couleur?.Trim();
        moto.Immatriculation = string.IsNullOrWhiteSpace(model.Immatriculation) ? null : model.Immatriculation.Trim().ToUpperInvariant();
        moto.NumeroChassis = model.NumeroChassis.Trim().ToUpperInvariant();
        moto.Kilometrage = model.Kilometrage;
        moto.PrixAchat = model.PrixAchat;
        moto.PrixVente = model.PrixVente;
        moto.PrixLocationJour = model.PrixLocationJour;
        moto.Caution = model.Caution;
        moto.DisponibleLocation = model.DisponibleLocation && !moto.EstVendue && model.StatutTechnique == StatutTechnique.Disponible;
        moto.DisponibleVente = model.DisponibleVente && !moto.EstVendue;
        moto.StatutTechnique = model.StatutTechnique;
    }

    private async Task<string?> ValiderUniciteAsync(MotoFormViewModel model, int? idExclu = null)
    {
        var chassis = model.NumeroChassis.Trim().ToUpper();
        var existsChassis = await _context.Motos.AnyAsync(m => m.NumeroChassis.ToUpper() == chassis && (!idExclu.HasValue || m.IdMoto != idExclu.Value));
        if (existsChassis)
            return "Le numéro de châssis existe déjà.";

        if (!string.IsNullOrWhiteSpace(model.Immatriculation))
        {
            var immat = model.Immatriculation.Trim().ToUpper();
            var existsImmat = await _context.Motos.AnyAsync(m => m.Immatriculation != null && m.Immatriculation.ToUpper() == immat && (!idExclu.HasValue || m.IdMoto != idExclu.Value));
            if (existsImmat)
                return "L'immatriculation existe déjà.";
        }

        return null;
    }

    private static string? ValiderImage(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;
        if (file.Length > TailleMaxImage) return "L'image ne doit pas dépasser 2 Mo.";
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ExtensionsAutorisees.Contains(ext))
            return "Format d'image non autorisé (jpg, jpeg, png, webp).";
        return null;
    }

    private async Task<string> EnregistrerImageAsync(IFormFile file)
    {
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "motos");
        Directory.CreateDirectory(uploadsDir);
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);
        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }
        return $"/uploads/motos/{fileName}";
    }

    private void SupprimerImagePhysique(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        try
        {
            var path = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath, path);
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de supprimer l'image {Path}", relativePath);
        }
    }
}

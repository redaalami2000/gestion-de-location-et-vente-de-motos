using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using GestionMotos.ViewModels.Reservation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Controllers;

public class PortailController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly IVenteService _venteService;
    private readonly UserManager<ApplicationUser> _userManager;

    public PortailController(ApplicationDbContext context, IReservationService reservationService, IVenteService venteService, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _reservationService = reservationService;
        _venteService = venteService;
        _userManager = userManager;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? dispo)
    {
        var query = _context.Motos.AsNoTracking().Where(m => !m.EstArchive && !m.EstVendue);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var r = q.Trim().ToLower();
            query = query.Where(m => m.Marque.ToLower().Contains(r) || m.Modele.ToLower().Contains(r) || (m.Couleur != null && m.Couleur.ToLower().Contains(r)));
        }
        if (dispo == "location") query = query.Where(m => m.DisponibleLocation && m.StatutTechnique == StatutTechnique.Disponible);
        if (dispo == "vente") query = query.Where(m => m.DisponibleVente && m.StatutTechnique != StatutTechnique.Indisponible);

        var motos = await query.OrderByDescending(m => m.DateAjout).ToListAsync();
        ViewBag.Recherche = q;
        ViewBag.Dispo = dispo;
        return View(motos);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == id && !m.EstArchive);
        if (moto == null) return NotFound();
        return View(moto);
    }

    [Authorize(Roles = "Client")]
    [HttpGet]
    public async Task<IActionResult> Reserver(int id)
    {
        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == id && !m.EstArchive && !m.EstVendue);
        if (moto == null) return NotFound();
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Details), new { id }); }
        ViewBag.Moto = moto;
        return View(new ReservationFormViewModel { IdMoto = id, IdClient = client.IdClient, DateDebut = DateTime.Today, DateFin = DateTime.Today.AddDays(1) });
    }

    [Authorize(Roles = "Client")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserver(ReservationFormViewModel model)
    {
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Index)); }
        model.IdClient = client.IdClient;
        var (success, error) = await _reservationService.CreateAsync(model);
        if (!success)
        {
            var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
            ViewBag.Moto = moto;
            ModelState.AddModelError(string.Empty, error ?? "Impossible de créer la réservation.");
            return View(model);
        }
        TempData["Success"] = "Votre demande de réservation a été envoyée avec succès.";
        return RedirectToAction(nameof(MesDemandes));
    }

    [Authorize(Roles = "Client")]
    [HttpGet]
    public async Task<IActionResult> Louer(int id)
    {
        var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == id && !m.EstArchive && !m.EstVendue);
        if (moto == null) return NotFound();
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Details), new { id }); }
        ViewBag.Moto = moto;
        return View(new ReservationFormViewModel { IdMoto = id, IdClient = client.IdClient, DateDebut = DateTime.Today, DateFin = DateTime.Today.AddDays(1) });
    }

    [Authorize(Roles = "Client")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(ReservationFormViewModel model)
    {
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Index)); }
        model.IdClient = client.IdClient;
        var (success, error) = await _reservationService.CreateAsync(model);
        if (!success)
        {
            var moto = await _context.Motos.AsNoTracking().FirstOrDefaultAsync(m => m.IdMoto == model.IdMoto);
            ViewBag.Moto = moto;
            ModelState.AddModelError(string.Empty, error ?? "Impossible de créer la demande de location.");
            return View(model);
        }
        TempData["Success"] = "Votre demande de location a été envoyée. Notre équipe la confirmera.";
        return RedirectToAction(nameof(MesDemandes));
    }

    [Authorize(Roles = "Client")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acheter(int id)
    {
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Details), new { id }); }
        var (success, error, _) = await _venteService.CreateDemandeClientAsync(client.IdClient, id, null);
        TempData[success ? "Success" : "Error"] = success ? "Votre demande d'achat a été envoyée. Notre équipe vous contactera pour confirmation." : (error ?? "Impossible d'envoyer la demande.");
        return RedirectToAction(nameof(MesDemandes));
    }

    [Authorize(Roles = "Client")]
    [HttpGet]
    public async Task<IActionResult> MesDemandes()
    {
        var client = await GetOrCreateClientAsync();
        if (client == null) { TempData["Error"] = "Profil client introuvable."; return RedirectToAction(nameof(Index)); }

        var reservations = await _context.Reservations.AsNoTracking().Include(r => r.Moto)
            .Where(r => r.IdClient == client.IdClient).OrderByDescending(r => r.DateReservation).ToListAsync();
        var locations = await _context.Locations.AsNoTracking().Include(l => l.Moto)
            .Where(l => l.IdClient == client.IdClient).OrderByDescending(l => l.DateLocation).ToListAsync();
        var ventes = await _context.Ventes.AsNoTracking().Include(v => v.Moto)
            .Where(v => v.IdClient == client.IdClient).OrderByDescending(v => v.DateVente).ToListAsync();

        ViewBag.Reservations = reservations;
        ViewBag.Locations = locations;
        ViewBag.Ventes = ventes;
        ViewBag.Client = client;
        return View();
    }

    private async Task<Client?> GetOrCreateClientAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null || string.IsNullOrWhiteSpace(user.Email)) return null;

        var email = user.Email.Trim().ToLower();
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Email != null && c.Email.ToLower() == email);
        if (client != null) return client;

        // Create a minimal client profile linked by email
        var names = (user.NomComplet ?? "Client").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        client = new Client
        {
            Prenom = names.Length > 0 ? names[0] : "Client",
            Nom = names.Length > 1 ? names[1] : "Portail",
            CIN = "PORTAIL-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            Telephone = user.PhoneNumber ?? "0000000000",
            Email = user.Email,
            Adresse = null,
            DateInscription = DateTime.Now,
            EstArchive = false
        };
        _context.Clients.Add(client);
        await _context.SaveChangesAsync();
        return client;
    }
}

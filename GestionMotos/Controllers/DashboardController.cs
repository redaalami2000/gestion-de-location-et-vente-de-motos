using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.ViewModels.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    public DashboardController(ApplicationDbContext context) { _context = context; }

    [HttpGet]
    public async Task<IActionResult> Index(string? periode = "mois", DateTime? du = null, DateTime? au = null)
    {
        var now = DateTime.Now;
        DateTime? from = periode switch
        {
            "jour" => now.Date,
            "semaine" => now.Date.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday),
            "annee" => new DateTime(now.Year, 1, 1),
            "tout" => null,
            "perso" => du?.Date,
            _ => new DateTime(now.Year, now.Month, 1)
        };
        DateTime? to = periode == "perso" ? au?.Date.AddDays(1).AddTicks(-1) : null;
        string periodeLabel = periode switch {
            "jour" => "Aujourd'hui",
            "semaine" => "Semaine en cours",
            "annee" => "Année en cours",
            "tout" => "Tout",
            "perso" => $"Période personnalisée ({du:dd/MM/yyyy} - {au:dd/MM/yyyy})",
            _ => "Mois en cours"
        };

        var paiementsQ = _context.Paiements.AsNoTracking().Where(p => !p.EstAnnule);
        var depensesQ = _context.Depenses.AsNoTracking();
        var ventesQ = _context.Ventes.AsNoTracking().Where(v => v.Statut == StatutVente.Confirmee);
        var locationsQ = _context.Locations.AsNoTracking().Where(l => l.Statut != StatutLocation.Annulee);

        if (from.HasValue)
        {
            paiementsQ = paiementsQ.Where(p => p.DatePaiement >= from.Value);
            depensesQ = depensesQ.Where(d => d.DateDepense >= from.Value);
            ventesQ = ventesQ.Where(v => v.DateVente >= from.Value);
            locationsQ = locationsQ.Where(l => l.DateLocation >= from.Value);
        }
        if (to.HasValue)
        {
            paiementsQ = paiementsQ.Where(p => p.DatePaiement <= to.Value);
            depensesQ = depensesQ.Where(d => d.DateDepense <= to.Value);
            ventesQ = ventesQ.Where(v => v.DateVente <= to.Value);
            locationsQ = locationsQ.Where(l => l.DateLocation <= to.Value);
        }

        var vm = new DashboardViewModel
        {
            Periode = periode ?? "mois",
            TotalMotos = await _context.Motos.CountAsync(m => !m.EstArchive),
            MotosDisponibles = await _context.Motos.CountAsync(m => !m.EstArchive && !m.EstVendue && m.DisponibleLocation),
            MotosVendues = await _context.Motos.CountAsync(m => m.EstVendue),
            MotosEnMaintenance = await _context.Motos.CountAsync(m => !m.EstArchive && m.StatutTechnique == StatutTechnique.EnMaintenance),
            TotalClients = await _context.Clients.CountAsync(c => !c.EstArchive),
            LocationsEnCours = await _context.Locations.CountAsync(l => l.Statut == StatutLocation.EnCours),
            LocationsEnRetard = await _context.Locations.CountAsync(l => l.Statut == StatutLocation.EnRetard),
            ReservationsEnAttente = await _context.Reservations.CountAsync(r => r.Statut == StatutReservation.EnAttente),
            ChiffreAffairesVentes = await ventesQ.SumAsync(v => (decimal?)v.MontantFinal) ?? 0,
            ChiffreAffairesLocations = await locationsQ.SumAsync(l => (decimal?)(l.MontantTotal + l.Penalite)) ?? 0,
            TotalEncaisse = await paiementsQ.SumAsync(p => (decimal?)p.Montant) ?? 0,
            TotalDepenses = await depensesQ.SumAsync(d => (decimal?)d.Montant) ?? 0
        };

        // Chart: last 6 months
        var startChart = new DateTime(now.Year, now.Month, 1).AddMonths(-5);
        for (int i = 0; i < 6; i++)
        {
            var monthStart = startChart.AddMonths(i);
            var monthEnd = monthStart.AddMonths(1);
            vm.ChartLabels.Add(monthStart.ToString("MMM yyyy"));
            vm.ChartPaiements.Add(await _context.Paiements.AsNoTracking().Where(p => !p.EstAnnule && p.DatePaiement >= monthStart && p.DatePaiement < monthEnd).SumAsync(p => (decimal?)p.Montant) ?? 0);
            vm.ChartDepenses.Add(await _context.Depenses.AsNoTracking().Where(d => d.DateDepense >= monthStart && d.DateDepense < monthEnd).SumAsync(d => (decimal?)d.Montant) ?? 0);
        }

        vm.DerniersPaiements = await _context.Paiements.AsNoTracking()
            .Include(p => p.Location)!.ThenInclude(l => l.Client)
            .Include(p => p.Vente)!.ThenInclude(v => v.Client)
            .OrderByDescending(p => p.DatePaiement).Take(5)
            .Select(p => new RecentItem
            {
                Titre = p.IdLocation.HasValue ? "Location #" + p.IdLocation : "Vente #" + p.IdVente,
                SousTitre = p.IdLocation.HasValue ? (p.Location != null && p.Location.Client != null ? p.Location.Client.Prenom + " " + p.Location.Client.Nom : "-") : (p.Vente != null && p.Vente.Client != null ? p.Vente.Client.Prenom + " " + p.Vente.Client.Nom : "-"),
                Montant = p.Montant.ToString("N2") + " DH",
                Date = p.DatePaiement.ToString("dd/MM/yyyy"),
                Badge = p.TypePaiement.ToString(),
                BadgeClass = "badge-soft-info"
            }).ToListAsync();

        vm.DernieresLocations = await _context.Locations.AsNoTracking().Include(l => l.Client).Include(l => l.Moto)
            .OrderByDescending(l => l.DateLocation).Take(5)
            .Select(l => new RecentItem
            {
                Titre = l.Client != null ? l.Client.Prenom + " " + l.Client.Nom : "-",
                SousTitre = l.Moto != null ? l.Moto.Marque + " " + l.Moto.Modele : "-",
                Montant = l.MontantTotal.ToString("N2") + " DH",
                Date = l.DateLocation.ToString("dd/MM/yyyy"),
                Badge = l.Statut.ToString(),
                BadgeClass = l.Statut == StatutLocation.EnCours ? "badge-soft-success" : l.Statut == StatutLocation.EnRetard ? "badge-soft-danger" : l.Statut == StatutLocation.Terminee ? "badge-soft-secondary" : "badge-soft-warning"
            }).ToListAsync();

        ViewData["PeriodeLabel"] = periodeLabel;
        return View(vm);
    }
}

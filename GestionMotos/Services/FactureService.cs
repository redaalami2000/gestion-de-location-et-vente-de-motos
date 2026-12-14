using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GestionMotos.Services;

public class FactureService : IFactureService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _config;
    private readonly ILogger<FactureService> _logger;
    public FactureService(ApplicationDbContext context, IConfiguration config, ILogger<FactureService> logger) { _context = context; _config = config; _logger = logger; }

    public async Task<List<Facture>> GetListAsync() =>
        await _context.Factures.AsNoTracking().Include(f => f.Client).OrderByDescending(f => f.DateEmission).Take(200).ToListAsync();

    public async Task<(bool Success, string? Error, string? FilePath)> GenererFactureVenteAsync(int venteId, string userId, string webRootPath)
    {
        try
        {
        var vente = await _context.Ventes.Include(v => v.Client).Include(v => v.Moto).Include(v => v.Paiements).FirstOrDefaultAsync(v => v.IdVente == venteId);
        if (vente == null) return (false, "Vente introuvable.", null);
        var numero = await NextNumeroAsync("FAC-V");
        var paye = vente.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde)).Sum(p => p.Montant);
        var solde = vente.MontantFinal - paye;
        var lines = new List<(string, string)>
        {
            ("Client", vente.Client != null ? $"{vente.Client.Prenom} {vente.Client.Nom} ({vente.Client.CIN})" : "-"),
            ("Moto", vente.Moto != null ? $"{vente.Moto.Marque} {vente.Moto.Modele} - {vente.Moto.NumeroChassis}" : "-"),
            ("Date de vente", vente.DateVente.ToString("dd/MM/yyyy")),
            ("Prix initial", $"{vente.PrixInitial:N2} DH"),
            ("Remise", $"{vente.Remise:N2} DH"),
            ("Montant final", $"{vente.MontantFinal:N2} DH"),
            ("Montant payé", $"{paye:N2} DH"),
            ("Solde", $"{solde:N2} DH"),
        };
        var path = SavePdf(numero, "FACTURE DE VENTE", lines, webRootPath);
        var facture = new Facture { Numero = numero, TypeDocument = TypeDocument.FactureVente, DateEmission = DateTime.Now, IdClient = vente.IdClient, IdMoto = vente.IdMoto, IdVente = vente.IdVente, MontantTotal = vente.MontantFinal, CheminFichier = path, CreeParUtilisateurId = userId };
        _context.Factures.Add(facture);
        vente.NumeroFacture = numero;
        await _context.SaveChangesAsync();
        return (true, null, path);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erreur génération facture vente {Id}", venteId); return (false, "Impossible de générer la facture de vente.", null); }
    }

    public async Task<(bool Success, string? Error, string? FilePath)> GenererContratLocationAsync(int locationId, string userId, string webRootPath)
    {
        try
        {
        var loc = await _context.Locations.Include(l => l.Client).Include(l => l.Moto).Include(l => l.Paiements).FirstOrDefaultAsync(l => l.IdLocation == locationId);
        if (loc == null) return (false, "Location introuvable.", null);
        var numero = await NextNumeroAsync("CTR-L");
        var paye = loc.Paiements.Where(p => !p.EstAnnule && (p.TypePaiement == TypePaiement.Avance || p.TypePaiement == TypePaiement.Solde || p.TypePaiement == TypePaiement.Penalite)).Sum(p => p.Montant);
        var lines = new List<(string, string)>
        {
            ("Client", loc.Client != null ? $"{loc.Client.Prenom} {loc.Client.Nom} ({loc.Client.CIN})" : "-"),
            ("Moto", loc.Moto != null ? $"{loc.Moto.Marque} {loc.Moto.Modele} - {loc.Moto.NumeroChassis}" : "-"),
            ("Date départ", loc.DateLocation.ToString("dd/MM/yyyy")),
            ("Date retour prévue", loc.DateRetourPrevue.ToString("dd/MM/yyyy")),
            ("Durée", $"{loc.Duree} jour(s)"),
            ("Prix / jour", $"{loc.PrixJournalier:N2} DH"),
            ("Montant location", $"{loc.MontantTotal:N2} DH"),
            ("Caution (séparée)", $"{loc.Caution:N2} DH"),
            ("Pénalité", $"{loc.Penalite:N2} DH"),
            ("Montant payé", $"{paye:N2} DH"),
            ("Solde", $"{(loc.MontantTotal + loc.Penalite - paye):N2} DH"),
            ("Statut", loc.Statut.ToString())
        };
        var path = SavePdf(numero, "CONTRAT DE LOCATION", lines, webRootPath);
        _context.Factures.Add(new Facture { Numero = numero, TypeDocument = TypeDocument.ContratLocation, DateEmission = DateTime.Now, IdClient = loc.IdClient, IdMoto = loc.IdMoto, IdLocation = loc.IdLocation, MontantTotal = loc.MontantTotal, CheminFichier = path, CreeParUtilisateurId = userId });
        await _context.SaveChangesAsync();
        return (true, null, path);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erreur génération contrat location {Id}", locationId); return (false, "Impossible de générer le contrat de location.", null); }
    }

    public async Task<(bool Success, string? Error, string? FilePath)> GenererRecuPaiementAsync(int paiementId, string userId, string webRootPath)
    {
        try
        {
        var p = await _context.Paiements.Include(x => x.Location)!.ThenInclude(l => l.Client)
            .Include(x => x.Location)!.ThenInclude(l => l.Moto)
            .Include(x => x.Vente)!.ThenInclude(v => v.Client)
            .Include(x => x.Vente)!.ThenInclude(v => v.Moto)
            .FirstOrDefaultAsync(x => x.IdPaiement == paiementId);
        if (p == null) return (false, "Paiement introuvable.", null);
        var numero = await NextNumeroAsync("REC-P");
        var source = p.IdLocation.HasValue ? $"Location #{p.IdLocation}" : $"Vente #{p.IdVente}";
        var client = p.IdLocation.HasValue ? p.Location?.Client : p.Vente?.Client;
        var moto = p.IdLocation.HasValue ? p.Location?.Moto : p.Vente?.Moto;
        var lines = new List<(string, string)>
        {
            ("Source", source),
            ("Client", client != null ? $"{client.Prenom} {client.Nom} ({client.CIN})" : "-"),
            ("Moto", moto != null ? $"{moto.Marque} {moto.Modele}" : "-"),
            ("Date paiement", p.DatePaiement.ToString("dd/MM/yyyy HH:mm")),
            ("Type", p.TypePaiement.ToString()),
            ("Mode", p.ModePaiement.ToString()),
            ("Montant", $"{p.Montant:N2} DH"),
            ("Référence", p.ReferenceTransaction ?? "-"),
            ("Statut", p.EstAnnule ? "Annulé" : "Validé")
        };
        var path = SavePdf(numero, "REÇU DE PAIEMENT", lines, webRootPath);
        _context.Factures.Add(new Facture { Numero = numero, TypeDocument = TypeDocument.RecuPaiement, DateEmission = DateTime.Now, IdClient = client?.IdClient, IdMoto = moto?.IdMoto, IdLocation = p.IdLocation, IdVente = p.IdVente, IdPaiement = p.IdPaiement, MontantTotal = p.Montant, CheminFichier = path, CreeParUtilisateurId = userId });
        await _context.SaveChangesAsync();
        return (true, null, path);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erreur génération reçu paiement {Id}", paiementId); return (false, "Impossible de générer le reçu de paiement.", null); }
    }

    public async Task<(bool Success, string? Error, string? FilePath)> GenererRecuRestitutionCautionAsync(int locationId, string userId, string webRootPath)
    {
        try
        {
        var loc = await _context.Locations.Include(l => l.Client).Include(l => l.Moto).Include(l => l.Retour).FirstOrDefaultAsync(l => l.IdLocation == locationId);
        if (loc == null) return (false, "Location introuvable.", null);
        if (loc.Retour == null) return (false, "Aucun retour enregistré pour cette location.", null);
        var r = loc.Retour;
        var numero = await NextNumeroAsync("REC-C");
        var lines = new List<(string, string)>
        {
            ("Location", $"#{loc.IdLocation}"),
            ("Client", loc.Client != null ? $"{loc.Client.Prenom} {loc.Client.Nom} ({loc.Client.CIN})" : "-"),
            ("Moto", loc.Moto != null ? $"{loc.Moto.Marque} {loc.Moto.Modele} - {loc.Moto.NumeroChassis}" : "-"),
            ("Date retour", r.DateRetour.ToString("dd/MM/yyyy")),
            ("Caution initiale", $"{loc.Caution:N2} DH"),
            ("Pénalité retard", $"{r.PenaliteRetard:N2} DH"),
            ("Montant retenu (dégâts)", $"{r.MontantRetenu:N2} DH"),
            ("Caution restituée", $"{r.MontantCautionRestituee:N2} DH"),
            ("État moto", r.EtatMoto),
            ("Observations", r.Observations ?? "-")
        };
        var path = SavePdf(numero, "REÇU DE RESTITUTION DE CAUTION", lines, webRootPath);
        _context.Factures.Add(new Facture { Numero = numero, TypeDocument = TypeDocument.RecuRestitutionCaution, DateEmission = DateTime.Now, IdClient = loc.IdClient, IdMoto = loc.IdMoto, IdLocation = loc.IdLocation, MontantTotal = r.MontantCautionRestituee, CheminFichier = path, CreeParUtilisateurId = userId });
        await _context.SaveChangesAsync();
        return (true, null, path);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erreur génération reçu caution {Id}", locationId); return (false, "Impossible de générer le reçu de restitution de caution.", null); }
    }

    public async Task<(bool Success, string? Error, string? FilePath)> GenererRapportAsync(DateTime? du, DateTime? au, string userId, string webRootPath)
    {
        try
        {
        var from = (du ?? DateTime.Today.AddMonths(-1)).Date;
        var to = (au ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var ventes = await _context.Ventes.AsNoTracking().Where(v => v.DateVente >= from && v.DateVente <= to && v.Statut == StatutVente.Confirmee).ToListAsync();
        var locations = await _context.Locations.AsNoTracking().Where(l => l.DateLocation >= from && l.DateLocation <= to && l.Statut != StatutLocation.Annulee).ToListAsync();
        var paiements = await _context.Paiements.AsNoTracking().Where(p => p.DatePaiement >= from && p.DatePaiement <= to && !p.EstAnnule).ToListAsync();
        var depenses = await _context.Depenses.AsNoTracking().Where(d => d.DateDepense >= from && d.DateDepense <= to).ToListAsync();

        var totalVentes = ventes.Sum(v => v.MontantFinal);
        var totalLocations = locations.Sum(l => l.MontantTotal + l.Penalite);
        var totalPaiements = paiements.Sum(p => p.Montant);
        var totalDepenses = depenses.Sum(d => d.Montant);

        var numero = await NextNumeroAsync("RPT");
        var lines = new List<(string, string)>
        {
            ("Période", $"{from:dd/MM/yyyy} au {to:dd/MM/yyyy}"),
            ("Nombre de ventes", ventes.Count.ToString()),
            ("Total ventes", $"{totalVentes:N2} DH"),
            ("Nombre de locations", locations.Count.ToString()),
            ("Total locations (+pénalités)", $"{totalLocations:N2} DH"),
            ("Nombre de paiements", paiements.Count.ToString()),
            ("Total paiements encaissés", $"{totalPaiements:N2} DH"),
            ("Nombre de dépenses", depenses.Count.ToString()),
            ("Total dépenses", $"{totalDepenses:N2} DH"),
            ("Résultat net (paiements - dépenses)", $"{(totalPaiements - totalDepenses):N2} DH")
        };
        var path = SavePdf(numero, "RAPPORT D'ACTIVITÉ", lines, webRootPath);
        _context.Factures.Add(new Facture { Numero = numero, TypeDocument = TypeDocument.RapportVente, DateEmission = DateTime.Now, MontantTotal = totalPaiements, CheminFichier = path, CreeParUtilisateurId = userId });
        await _context.SaveChangesAsync();
        return (true, null, path);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erreur génération rapport"); return (false, "Impossible de générer le rapport.", null); }
    }

    private async Task<string> NextNumeroAsync(string prefix)
    {
        var year = DateTime.Now.Year;
        var basePrefix = $"{prefix}-{year}-";
        var count = await _context.Factures.CountAsync(f => f.Numero.StartsWith(basePrefix));
        string numero;
        int i = count + 1;
        do { numero = $"{basePrefix}{i:0000}"; i++; } while (await _context.Factures.AnyAsync(f => f.Numero == numero));
        return numero;
    }

    private string SavePdf(string numero, string titre, List<(string Label, string Value)> lines, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "documents");
        Directory.CreateDirectory(folder);
        var fileName = $"{numero}.pdf";
        var fullPath = Path.Combine(folder, fileName);

        var company = _config["Entreprise:Nom"] ?? "GestionMotos";
        var adresse = _config["Entreprise:Adresse"] ?? "";
        var tel = _config["Entreprise:Telephone"] ?? "";
        var email = _config["Entreprise:Email"] ?? "";

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(30);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(11));
                page.Header().Column(col =>
                {
                    col.Item().Text(company).FontSize(18).SemiBold().FontColor(Colors.Blue.Darken2);
                    if (!string.IsNullOrWhiteSpace(adresse)) col.Item().Text(adresse).FontSize(9);
                    if (!string.IsNullOrWhiteSpace(tel) || !string.IsNullOrWhiteSpace(email)) col.Item().Text($"{tel}  {email}".Trim()).FontSize(9);
                    col.Item().PaddingTop(10).Text(titre).FontSize(16).SemiBold();
                    col.Item().Text($"N°: {numero}").FontSize(10);
                    col.Item().Text($"Date: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(10);
                    col.Item().LineHorizontal(1);
                });
                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(cols => { cols.RelativeColumn(1); cols.RelativeColumn(2); });
                    foreach (var (label, value) in lines)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(label).SemiBold();
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(value ?? "-");
                    }
                });
                page.Footer().AlignCenter().Text(x => { x.Span("Document généré par GestionMotos - "); x.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm")); });
            });
        }).GeneratePdf(fullPath);

        return $"/documents/{fileName}";
    }
}

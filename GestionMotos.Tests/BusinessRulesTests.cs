using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.Services;
using GestionMotos.ViewModels.Location;
using GestionMotos.ViewModels.Paiement;
using GestionMotos.ViewModels.Reservation;
using GestionMotos.ViewModels.Vente;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace GestionMotos.Tests;

public class BusinessRulesTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static IConfiguration Config() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["ReglesMetier:PenaliteRetardParJour"] = "100" })
        .Build();

    private static Client MakeClient(int id = 1) => new() { IdClient = id, Nom = "Doe", Prenom = "John", CIN = $"C{id}", Telephone = "0600000000" };
    private static Moto MakeMoto(int id = 1, bool dispoLoc = true, bool dispoVente = true, bool vendue = false) => new()
    {
        IdMoto = id, Marque = "Yamaha", Modele = "MT", Cylindree = 125, Annee = 2024, NumeroChassis = $"CH{id}",
        PrixLocationJour = 200, Caution = 1000, PrixVente = 50000, DisponibleLocation = dispoLoc, DisponibleVente = dispoVente, EstVendue = vendue,
        StatutTechnique = vendue ? StatutTechnique.Indisponible : StatutTechnique.Disponible
    };

    [Fact]
    public async Task Vente_Bloque_Si_Moto_Deja_Vendue()
    {
        using var ctx = CreateContext(nameof(Vente_Bloque_Si_Moto_Deja_Vendue));
        ctx.Clients.Add(MakeClient());
        ctx.Motos.Add(MakeMoto(vendue: true, dispoVente: false, dispoLoc: false));
        await ctx.SaveChangesAsync();

        var service = new VenteService(ctx, NullLogger<VenteService>.Instance);
        var (ok, error, _) = await service.CreateAsync(new VenteFormViewModel { IdClient = 1, IdMoto = 1, DateVente = DateTime.Today, PrixInitial = 50000, MontantFinal = 50000 });

        Assert.False(ok);
        Assert.Contains("vendue", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Vente_Marque_Moto_Comme_Vendue()
    {
        using var ctx = CreateContext(nameof(Vente_Marque_Moto_Comme_Vendue));
        ctx.Clients.Add(MakeClient());
        ctx.Motos.Add(MakeMoto());
        await ctx.SaveChangesAsync();

        var service = new VenteService(ctx, NullLogger<VenteService>.Instance);
        var (ok, error, _) = await service.CreateAsync(new VenteFormViewModel { IdClient = 1, IdMoto = 1, DateVente = DateTime.Today, PrixInitial = 50000, MontantFinal = 48000, Remise = 2000 });

        Assert.True(ok);
        var moto = await ctx.Motos.FindAsync(1);
        Assert.True(moto!.EstVendue);
        Assert.False(moto.DisponibleLocation);
        Assert.False(moto.DisponibleVente);
        var vente = await ctx.Ventes.SingleAsync();
        Assert.Equal(48000, vente.MontantFinal);
    }

    [Fact]
    public async Task Paiement_Refuse_Depassement_Solde_Vente()
    {
        using var ctx = CreateContext(nameof(Paiement_Refuse_Depassement_Solde_Vente));
        ctx.Clients.Add(MakeClient());
        ctx.Motos.Add(MakeMoto());
        ctx.Ventes.Add(new Vente { IdVente = 1, IdClient = 1, IdMoto = 1, DateVente = DateTime.Today, PrixInitial = 1000, MontantFinal = 1000, Statut = StatutVente.Confirmee });
        await ctx.SaveChangesAsync();

        var service = new PaiementService(ctx, NullLogger<PaiementService>.Instance);
        var (ok, error) = await service.CreateAsync(new PaiementFormViewModel
        {
            IdVente = 1, DatePaiement = DateTime.Now, Montant = 1500, ModePaiement = ModePaiement.Especes, TypePaiement = TypePaiement.Avance
        }, "user1");

        Assert.False(ok);
        Assert.Contains("solde", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Location_Bloquee_Si_Chevauchement()
    {
        using var ctx = CreateContext(nameof(Location_Bloquee_Si_Chevauchement));
        ctx.Clients.Add(MakeClient());
        ctx.Motos.Add(MakeMoto());
        ctx.Locations.Add(new Location
        {
            IdLocation = 1, IdClient = 1, IdMoto = 1, DateLocation = DateTime.Today, DateRetourPrevue = DateTime.Today.AddDays(3),
            Duree = 3, PrixJournalier = 200, Caution = 1000, MontantTotal = 600, Statut = StatutLocation.EnCours
        });
        await ctx.SaveChangesAsync();

        var service = new LocationService(ctx, NullLogger<LocationService>.Instance);
        var (ok, error) = await service.CreateAsync(new LocationFormViewModel
        {
            IdClient = 1, IdMoto = 1, DateLocation = DateTime.Today.AddDays(2), DateRetourPrevue = DateTime.Today.AddDays(5),
            PrixJournalier = 200, Caution = 1000
        });

        Assert.False(ok);
        Assert.Contains("location active", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Reservation_Bloquee_Si_Chevauchement()
    {
        using var ctx = CreateContext(nameof(Reservation_Bloquee_Si_Chevauchement));
        ctx.Clients.Add(MakeClient());
        ctx.Motos.Add(MakeMoto());
        ctx.Reservations.Add(new Reservation
        {
            IdReservation = 1, IdClient = 1, IdMoto = 1, DateDebut = DateTime.Today, DateFin = DateTime.Today.AddDays(2),
            Statut = StatutReservation.Confirmee, MontantEstime = 400
        });
        await ctx.SaveChangesAsync();

        var service = new ReservationService(ctx, NullLogger<ReservationService>.Instance);
        var (ok, error) = await service.CreateAsync(new ReservationFormViewModel
        {
            IdClient = 1, IdMoto = 1, DateDebut = DateTime.Today.AddDays(1), DateFin = DateTime.Today.AddDays(3), Statut = StatutReservation.Confirmee
        });

        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}

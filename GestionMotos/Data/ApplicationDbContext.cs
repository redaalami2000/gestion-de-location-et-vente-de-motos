using GestionMotos.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Moto> Motos => Set<Moto>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Vente> Ventes => Set<Vente>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Retour> Retours => Set<Retour>();
    public DbSet<Maintenance> Maintenances => Set<Maintenance>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<Facture> Factures => Set<Facture>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Moto>(entity =>
        {
            entity.HasKey(m => m.IdMoto);
            entity.HasIndex(m => m.NumeroChassis).IsUnique();
            entity.HasIndex(m => m.Immatriculation).IsUnique().HasFilter("[Immatriculation] IS NOT NULL");
            entity.Property(m => m.PrixAchat).HasPrecision(18, 2);
            entity.Property(m => m.PrixVente).HasPrecision(18, 2);
            entity.Property(m => m.PrixLocationJour).HasPrecision(18, 2);
            entity.Property(m => m.Caution).HasPrecision(18, 2);
            entity.Property(m => m.RowVersion).IsRowVersion();
        });

        builder.Entity<Client>(entity =>
        {
            entity.HasKey(c => c.IdClient);
            entity.HasIndex(c => c.CIN).IsUnique();
            entity.HasIndex(c => new { c.Nom, c.Prenom });
            entity.HasIndex(c => c.Telephone);
        });

        builder.Entity<Reservation>(entity =>
        {
            entity.HasKey(r => r.IdReservation);
            entity.Property(r => r.MontantEstime).HasPrecision(18, 2);
            entity.Property(r => r.RowVersion).IsRowVersion();
            entity.HasOne(r => r.Client)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.IdClient)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Moto)
                .WithMany(m => m.Reservations)
                .HasForeignKey(r => r.IdMoto)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r => new { r.IdMoto, r.DateDebut, r.DateFin, r.Statut });
        });

        builder.Entity<Location>(entity =>
        {
            entity.HasKey(l => l.IdLocation);
            entity.Property(l => l.PrixJournalier).HasPrecision(18, 2);
            entity.Property(l => l.Caution).HasPrecision(18, 2);
            entity.Property(l => l.MontantTotal).HasPrecision(18, 2);
            entity.Property(l => l.Penalite).HasPrecision(18, 2);
            entity.Property(l => l.RowVersion).IsRowVersion();
            entity.HasOne(l => l.Client)
                .WithMany(c => c.Locations)
                .HasForeignKey(l => l.IdClient)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.Moto)
                .WithMany(m => m.Locations)
                .HasForeignKey(l => l.IdMoto)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.Reservation)
                .WithOne(r => r.Location)
                .HasForeignKey<Location>(l => l.IdReservation)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(l => l.IdReservation).IsUnique().HasFilter("[IdReservation] IS NOT NULL");
            entity.HasIndex(l => new { l.IdMoto, l.DateLocation, l.DateRetourPrevue, l.Statut });
        });

        builder.Entity<Vente>(entity =>
        {
            entity.HasKey(v => v.IdVente);
            entity.Property(v => v.PrixInitial).HasPrecision(18, 2);
            entity.Property(v => v.Remise).HasPrecision(18, 2);
            entity.Property(v => v.MontantFinal).HasPrecision(18, 2);
            entity.HasOne(v => v.Client)
                .WithMany(c => c.Ventes)
                .HasForeignKey(v => v.IdClient)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(v => v.Moto)
                .WithMany(m => m.Ventes)
                .HasForeignKey(v => v.IdMoto)
                .OnDelete(DeleteBehavior.Restrict);
            // Une seule vente confirmée par moto
            entity.HasIndex(v => v.IdMoto)
                .IsUnique()
                .HasFilter("[Statut] = 0");
            entity.HasIndex(v => v.NumeroFacture).IsUnique().HasFilter("[NumeroFacture] IS NOT NULL");
        });

        builder.Entity<Paiement>(entity =>
        {
            entity.HasKey(p => p.IdPaiement);
            entity.Property(p => p.Montant).HasPrecision(18, 2);
            entity.HasOne(p => p.Location)
                .WithMany(l => l.Paiements)
                .HasForeignKey(p => p.IdLocation)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Vente)
                .WithMany(v => v.Paiements)
                .HasForeignKey(p => p.IdVente)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Utilisateur)
                .WithMany()
                .HasForeignKey(p => p.IdUtilisateur)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Paiement_Cible",
                "([IdLocation] IS NOT NULL AND [IdVente] IS NULL) OR ([IdLocation] IS NULL AND [IdVente] IS NOT NULL)"));
            entity.HasIndex(p => p.DatePaiement);
        });

        builder.Entity<Retour>(entity =>
        {
            entity.HasKey(r => r.IdRetour);
            entity.Property(r => r.PenaliteRetard).HasPrecision(18, 2);
            entity.Property(r => r.MontantRetenu).HasPrecision(18, 2);
            entity.Property(r => r.MontantCautionRestituee).HasPrecision(18, 2);
            entity.HasOne(r => r.Location)
                .WithOne(l => l.Retour)
                .HasForeignKey<Retour>(r => r.IdLocation)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r => r.IdLocation).IsUnique();
        });

        builder.Entity<Maintenance>(entity =>
        {
            entity.HasKey(m => m.IdMaintenance);
            entity.Property(m => m.Cout).HasPrecision(18, 2);
            entity.HasOne(m => m.Moto)
                .WithMany(mo => mo.Maintenances)
                .HasForeignKey(m => m.IdMoto)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(m => new { m.IdMoto, m.DateDebut });
        });

        builder.Entity<Depense>(entity =>
        {
            entity.HasKey(d => d.IdDepense);
            entity.Property(d => d.Montant).HasPrecision(18, 2);
            entity.HasOne(d => d.Moto)
                .WithMany(m => m.Depenses)
                .HasForeignKey(d => d.IdMoto)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(d => d.DateDepense);
        });

        builder.Entity<Facture>(entity =>
        {
            entity.HasKey(f => f.IdFacture);
            entity.HasIndex(f => f.Numero).IsUnique();
            entity.Property(f => f.MontantTotal).HasPrecision(18, 2);
            entity.HasOne(f => f.Client).WithMany().HasForeignKey(f => f.IdClient).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.Moto).WithMany().HasForeignKey(f => f.IdMoto).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.Location).WithMany().HasForeignKey(f => f.IdLocation).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.Vente).WithMany().HasForeignKey(f => f.IdVente).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.Paiement).WithMany().HasForeignKey(f => f.IdPaiement).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.CreeParUtilisateur).WithMany().HasForeignKey(f => f.CreeParUtilisateurId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

using GestionMotos.Models;

namespace GestionMotos.ViewModels.Moto;

public class MotoDetailsViewModel
{
    public int IdMoto { get; set; }
    public string Marque { get; set; } = string.Empty;
    public string Modele { get; set; } = string.Empty;
    public int Cylindree { get; set; }
    public int Annee { get; set; }
    public string? Couleur { get; set; }
    public string? Immatriculation { get; set; }
    public string NumeroChassis { get; set; } = string.Empty;
    public int Kilometrage { get; set; }
    public decimal PrixAchat { get; set; }
    public decimal PrixVente { get; set; }
    public decimal PrixLocationJour { get; set; }
    public decimal Caution { get; set; }
    public string? ImagePath { get; set; }
    public bool DisponibleLocation { get; set; }
    public bool DisponibleVente { get; set; }
    public StatutTechnique StatutTechnique { get; set; }
    public bool EstVendue { get; set; }
    public bool EstArchive { get; set; }
    public DateTime DateAjout { get; set; }

    public List<LocationHistoriqueItem> Locations { get; set; } = new();
    public List<MaintenanceHistoriqueItem> Maintenances { get; set; } = new();
    public VenteHistoriqueItem? Vente { get; set; }
}

public class LocationHistoriqueItem
{
    public int IdLocation { get; set; }
    public string Client { get; set; } = string.Empty;
    public DateTime DateLocation { get; set; }
    public DateTime DateRetourPrevue { get; set; }
    public DateTime? DateRetourReelle { get; set; }
    public decimal MontantTotal { get; set; }
    public StatutLocation Statut { get; set; }
}

public class MaintenanceHistoriqueItem
{
    public int IdMaintenance { get; set; }
    public TypeIntervention TypeIntervention { get; set; }
    public DateTime DateDebut { get; set; }
    public DateTime? DateFin { get; set; }
    public decimal Cout { get; set; }
    public StatutMaintenance Statut { get; set; }
}

public class VenteHistoriqueItem
{
    public int IdVente { get; set; }
    public string Client { get; set; } = string.Empty;
    public DateTime DateVente { get; set; }
    public decimal MontantFinal { get; set; }
    public StatutVente Statut { get; set; }
}

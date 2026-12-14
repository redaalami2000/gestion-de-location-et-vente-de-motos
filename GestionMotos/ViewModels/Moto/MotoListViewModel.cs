using GestionMotos.Models;

namespace GestionMotos.ViewModels.Moto;

public class MotoListViewModel
{
    public string? Recherche { get; set; }
    public bool? DisponibleLocation { get; set; }
    public bool? DisponibleVente { get; set; }
    public StatutTechnique? StatutTechnique { get; set; }
    public bool AfficherArchives { get; set; }

    public List<MotoListItemViewModel> Motos { get; set; } = new();
}

public class MotoListItemViewModel
{
    public int IdMoto { get; set; }
    public string Marque { get; set; } = string.Empty;
    public string Modele { get; set; } = string.Empty;
    public int Cylindree { get; set; }
    public string? Immatriculation { get; set; }
    public string NumeroChassis { get; set; } = string.Empty;
    public int Annee { get; set; }
    public decimal PrixLocationJour { get; set; }
    public decimal PrixVente { get; set; }
    public bool DisponibleLocation { get; set; }
    public bool DisponibleVente { get; set; }
    public StatutTechnique StatutTechnique { get; set; }
    public bool EstVendue { get; set; }
    public bool EstArchive { get; set; }
    public string? ImagePath { get; set; }
}

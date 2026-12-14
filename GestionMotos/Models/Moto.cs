using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Moto
{
    public int IdMoto { get; set; }

    [Required(ErrorMessage = "La marque est obligatoire.")]
    [StringLength(60)]
    public string Marque { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le modèle est obligatoire.")]
    [StringLength(60)]
    public string Modele { get; set; } = string.Empty;

    [Range(50, 3000, ErrorMessage = "La cylindrée doit être comprise entre 50 et 3000 cm³.")]
    public int Cylindree { get; set; }

    [Range(1900, 2100, ErrorMessage = "L'année est invalide.")]
    public int Annee { get; set; }

    [StringLength(40)]
    public string? Couleur { get; set; }

    [StringLength(30)]
    public string? Immatriculation { get; set; }

    [Required(ErrorMessage = "Le numéro de châssis est obligatoire.")]
    [StringLength(60)]
    public string NumeroChassis { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Le kilométrage ne peut pas être négatif.")]
    public int Kilometrage { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PrixAchat { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PrixVente { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PrixLocationJour { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal Caution { get; set; }

    [StringLength(260)]
    public string? ImagePath { get; set; }

    public bool DisponibleLocation { get; set; }

    public bool DisponibleVente { get; set; }

    public StatutTechnique StatutTechnique { get; set; } = StatutTechnique.Disponible;

    public bool EstVendue { get; set; }

    public bool EstArchive { get; set; }

    public DateTime DateAjout { get; set; } = DateTime.Now;

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Location> Locations { get; set; } = new List<Location>();
    public ICollection<Vente> Ventes { get; set; } = new List<Vente>();
    public ICollection<Maintenance> Maintenances { get; set; } = new List<Maintenance>();
    public ICollection<Depense> Depenses { get; set; } = new List<Depense>();

    [NotMapped]
    public string NomComplet => $"{Marque} {Modele}";
}

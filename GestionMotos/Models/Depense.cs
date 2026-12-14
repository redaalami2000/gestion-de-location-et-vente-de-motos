using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Depense
{
    public int IdDepense { get; set; }

    [Required(ErrorMessage = "Le libellé est obligatoire.")]
    [StringLength(150)]
    public string Libelle { get; set; } = string.Empty;

    public CategorieDepense Categorie { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, 99999999, ErrorMessage = "Le montant doit être supérieur à 0.")]
    public decimal Montant { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateDepense { get; set; } = DateTime.Now;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(80)]
    public string? Reference { get; set; }

    public int? IdMoto { get; set; }

    public Moto? Moto { get; set; }
}

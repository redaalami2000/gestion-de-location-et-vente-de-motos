using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Retour
{
    public int IdRetour { get; set; }

    [Required]
    public int IdLocation { get; set; }

    public DateTime DateRetour { get; set; } = DateTime.Now;

    [Range(0, int.MaxValue)]
    public int KilometrageRetour { get; set; }

    [Required(ErrorMessage = "L'état de la moto est obligatoire.")]
    [StringLength(100)]
    public string EtatMoto { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Observations { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PenaliteRetard { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal MontantRetenu { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal MontantCautionRestituee { get; set; }

    public Location? Location { get; set; }
}

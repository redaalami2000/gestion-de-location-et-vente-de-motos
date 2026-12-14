using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Maintenance
{
    public int IdMaintenance { get; set; }

    [Required]
    public int IdMoto { get; set; }

    public TypeIntervention TypeIntervention { get; set; }

    [Required(ErrorMessage = "La description est obligatoire.")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime DateDebut { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFin { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal Cout { get; set; }

    [StringLength(120)]
    public string? Mecanicien { get; set; }

    public StatutMaintenance Statut { get; set; } = StatutMaintenance.Planifiee;

    public Moto? Moto { get; set; }
}

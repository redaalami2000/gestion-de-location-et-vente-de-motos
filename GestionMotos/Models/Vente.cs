using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Vente
{
    public int IdVente { get; set; }

    [Required]
    public int IdClient { get; set; }

    [Required]
    public int IdMoto { get; set; }

    public DateTime DateVente { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PrixInitial { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal Remise { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal MontantFinal { get; set; }

    public StatutVente Statut { get; set; } = StatutVente.Confirmee;

    [StringLength(40)]
    public string? NumeroFacture { get; set; }

    public Client? Client { get; set; }
    public Moto? Moto { get; set; }
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}

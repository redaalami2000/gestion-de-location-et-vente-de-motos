using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Facture
{
    public int IdFacture { get; set; }

    [Required]
    [StringLength(40)]
    public string Numero { get; set; } = string.Empty;

    public TypeDocument TypeDocument { get; set; }

    public DateTime DateEmission { get; set; } = DateTime.Now;

    public int? IdClient { get; set; }
    public int? IdMoto { get; set; }
    public int? IdLocation { get; set; }
    public int? IdVente { get; set; }
    public int? IdPaiement { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MontantTotal { get; set; }

    [StringLength(300)]
    public string? CheminFichier { get; set; }

    [StringLength(450)]
    public string? CreeParUtilisateurId { get; set; }

    public Client? Client { get; set; }
    public Moto? Moto { get; set; }
    public Location? Location { get; set; }
    public Vente? Vente { get; set; }
    public Paiement? Paiement { get; set; }
    public ApplicationUser? CreeParUtilisateur { get; set; }
}

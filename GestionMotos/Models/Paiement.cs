using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Paiement
{
    public int IdPaiement { get; set; }

    public int? IdLocation { get; set; }

    public int? IdVente { get; set; }

    public DateTime DatePaiement { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, 99999999, ErrorMessage = "Le montant doit être supérieur à 0.")]
    public decimal Montant { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public TypePaiement TypePaiement { get; set; }

    [StringLength(80)]
    public string? ReferenceTransaction { get; set; }

    [Required]
    public string IdUtilisateur { get; set; } = string.Empty;

    public bool EstAnnule { get; set; }

    [StringLength(300)]
    public string? MotifAnnulation { get; set; }

    public Location? Location { get; set; }
    public Vente? Vente { get; set; }
    public ApplicationUser? Utilisateur { get; set; }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Location
{
    public int IdLocation { get; set; }

    [Required]
    public int IdClient { get; set; }

    [Required]
    public int IdMoto { get; set; }

    public int? IdReservation { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateLocation { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateRetourPrevue { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateRetourReelle { get; set; }

    [Range(1, 3650)]
    public int Duree { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal PrixJournalier { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal Caution { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal MontantTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal Penalite { get; set; }

    public StatutLocation Statut { get; set; } = StatutLocation.EnCours;

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public Client? Client { get; set; }
    public Moto? Moto { get; set; }
    public Reservation? Reservation { get; set; }
    public Retour? Retour { get; set; }
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}

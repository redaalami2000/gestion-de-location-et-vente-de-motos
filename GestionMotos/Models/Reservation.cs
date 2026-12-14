using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GestionMotos.Models;

public class Reservation
{
    public int IdReservation { get; set; }

    [Required]
    public int IdClient { get; set; }

    [Required]
    public int IdMoto { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateDebut { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateFin { get; set; }

    public DateTime DateReservation { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 99999999)]
    public decimal MontantEstime { get; set; }

    public StatutReservation Statut { get; set; } = StatutReservation.EnAttente;

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public Client? Client { get; set; }
    public Moto? Moto { get; set; }
    public Location? Location { get; set; }
}

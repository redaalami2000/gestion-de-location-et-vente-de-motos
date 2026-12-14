using System.ComponentModel.DataAnnotations;

namespace GestionMotos.Models;

public class Client
{
    public int IdClient { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(80)]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le CIN est obligatoire.")]
    [StringLength(20)]
    public string CIN { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le téléphone est obligatoire.")]
    [StringLength(30)]
    [Phone(ErrorMessage = "Le numéro de téléphone est invalide.")]
    public string Telephone { get; set; } = string.Empty;

    [StringLength(120)]
    [EmailAddress(ErrorMessage = "L'adresse e-mail est invalide.")]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    public DateTime DateInscription { get; set; } = DateTime.Now;

    [StringLength(40)]
    public string? NumeroPermis { get; set; }

    [StringLength(20)]
    public string? CategoriePermis { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateExpirationPermis { get; set; }

    public bool EstArchive { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Location> Locations { get; set; } = new List<Location>();
    public ICollection<Vente> Ventes { get; set; } = new List<Vente>();

    public string NomComplet => $"{Prenom} {Nom}";
}

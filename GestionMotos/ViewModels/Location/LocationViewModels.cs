using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Location;

public class LocationListViewModel
{
    public string? Recherche { get; set; }
    public StatutLocation? Statut { get; set; }
    public DateTime? DateDebut { get; set; }
    public DateTime? DateFin { get; set; }
    public List<LocationListItemViewModel> Locations { get; set; } = new();
}

public class LocationListItemViewModel
{
    public int IdLocation { get; set; }
    public string Client { get; set; } = string.Empty;
    public string Moto { get; set; } = string.Empty;
    public DateTime DateLocation { get; set; }
    public DateTime DateRetourPrevue { get; set; }
    public DateTime? DateRetourReelle { get; set; }
    public decimal MontantTotal { get; set; }
    public decimal Penalite { get; set; }
    public StatutLocation Statut { get; set; }
}

public class LocationFormViewModel
{
    public int? IdLocation { get; set; }

    [Display(Name = "Réservation (optionnelle)")]
    public int? IdReservation { get; set; }

    [Required(ErrorMessage = "Le client est obligatoire.")]
    [Display(Name = "Client")]
    public int IdClient { get; set; }

    [Required(ErrorMessage = "La moto est obligatoire.")]
    [Display(Name = "Moto")]
    public int IdMoto { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de départ")]
    public DateTime DateLocation { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de retour prévue")]
    public DateTime DateRetourPrevue { get; set; } = DateTime.Today.AddDays(1);

    [Display(Name = "Prix journalier (DH)")]
    [Range(0, 99999999)]
    public decimal PrixJournalier { get; set; }

    [Display(Name = "Caution (DH)")]
    [Range(0, 99999999)]
    public decimal Caution { get; set; }

    [Display(Name = "Montant total (DH)")]
    public decimal MontantTotal { get; set; }

    public int Duree { get; set; }
    public StatutLocation Statut { get; set; } = StatutLocation.EnCours;

    public List<SelectListItem> Clients { get; set; } = new();
    public List<SelectListItem> Motos { get; set; } = new();
    public List<SelectListItem> ReservationsConfirmees { get; set; } = new();
}

public class LocationDetailsViewModel
{
    public int IdLocation { get; set; }
    public string Client { get; set; } = string.Empty;
    public int IdClient { get; set; }
    public string Moto { get; set; } = string.Empty;
    public int IdMoto { get; set; }
    public int? IdReservation { get; set; }
    public DateTime DateLocation { get; set; }
    public DateTime DateRetourPrevue { get; set; }
    public DateTime? DateRetourReelle { get; set; }
    public int Duree { get; set; }
    public decimal PrixJournalier { get; set; }
    public decimal Caution { get; set; }
    public decimal MontantTotal { get; set; }
    public decimal Penalite { get; set; }
    public StatutLocation Statut { get; set; }
    public decimal TotalPaye { get; set; }
    public decimal Solde { get; set; }
}

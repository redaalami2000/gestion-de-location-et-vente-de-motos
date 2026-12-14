using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Reservation;

public class ReservationListViewModel
{
    public string? Recherche { get; set; }
    public StatutReservation? Statut { get; set; }
    public DateTime? DateDebut { get; set; }
    public DateTime? DateFin { get; set; }
    public List<ReservationListItemViewModel> Reservations { get; set; } = new();
}

public class ReservationListItemViewModel
{
    public int IdReservation { get; set; }
    public string Client { get; set; } = string.Empty;
    public string Moto { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public DateTime DateReservation { get; set; }
    public decimal MontantEstime { get; set; }
    public StatutReservation Statut { get; set; }
    public int IdClient { get; set; }
    public int IdMoto { get; set; }
}

public class ReservationFormViewModel
{
    public int? IdReservation { get; set; }

    [Required(ErrorMessage = "Le client est obligatoire.")]
    [Display(Name = "Client")]
    public int IdClient { get; set; }

    [Required(ErrorMessage = "La moto est obligatoire.")]
    [Display(Name = "Moto")]
    public int IdMoto { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de début")]
    public DateTime DateDebut { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "La date de fin est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de fin")]
    public DateTime DateFin { get; set; } = DateTime.Today.AddDays(1);

    [Display(Name = "Montant estimé (DH)")]
    public decimal MontantEstime { get; set; }

    public StatutReservation Statut { get; set; } = StatutReservation.EnAttente;

    public List<SelectListItem> Clients { get; set; } = new();
    public List<SelectListItem> Motos { get; set; } = new();
}

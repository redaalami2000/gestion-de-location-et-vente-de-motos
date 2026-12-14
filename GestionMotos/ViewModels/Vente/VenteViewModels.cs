using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Vente;

public class VenteListViewModel
{
    public string? Recherche { get; set; }
    public StatutVente? Statut { get; set; }
    public List<VenteListItemViewModel> Ventes { get; set; } = new();
}

public class VenteListItemViewModel
{
    public int IdVente { get; set; }
    public string Client { get; set; } = string.Empty;
    public string Moto { get; set; } = string.Empty;
    public DateTime DateVente { get; set; }
    public decimal MontantFinal { get; set; }
    public decimal MontantPaye { get; set; }
    public decimal Solde => MontantFinal - MontantPaye;
    public StatutVente Statut { get; set; }
}

public class VenteFormViewModel
{
    [Required(ErrorMessage = "Le client est obligatoire.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un client.")]
    [Display(Name = "Client")]
    public int IdClient { get; set; }

    [Required(ErrorMessage = "La moto est obligatoire.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner une moto.")]
    [Display(Name = "Moto")]
    public int IdMoto { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de vente")]
    public DateTime DateVente { get; set; } = DateTime.Today;

    [Range(0, 99999999)]
    [Display(Name = "Prix initial (DH)")]
    public decimal PrixInitial { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Remise (DH)")]
    public decimal Remise { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Montant final (DH)")]
    public decimal MontantFinal { get; set; }

    public List<SelectListItem> Clients { get; set; } = new();
    public List<SelectListItem> MotosDisponibles { get; set; } = new();
}

public class VenteDetailsViewModel
{
    public int IdVente { get; set; }
    public string Client { get; set; } = string.Empty;
    public int IdClient { get; set; }
    public string Moto { get; set; } = string.Empty;
    public int IdMoto { get; set; }
    public DateTime DateVente { get; set; }
    public decimal PrixInitial { get; set; }
    public decimal Remise { get; set; }
    public decimal MontantFinal { get; set; }
    public StatutVente Statut { get; set; }
    public string? NumeroFacture { get; set; }
    public decimal MontantPaye { get; set; }
    public decimal Solde => MontantFinal - MontantPaye;
    public List<PaiementResumeViewModel> Paiements { get; set; } = new();
}

public class PaiementResumeViewModel
{
    public int IdPaiement { get; set; }
    public DateTime DatePaiement { get; set; }
    public decimal Montant { get; set; }
    public ModePaiement ModePaiement { get; set; }
    public TypePaiement TypePaiement { get; set; }
    public bool EstAnnule { get; set; }
}

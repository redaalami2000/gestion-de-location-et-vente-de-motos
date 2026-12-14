using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Paiement;

public class PaiementListViewModel
{
    public string? Recherche { get; set; }
    public TypePaiement? TypePaiement { get; set; }
    public ModePaiement? ModePaiement { get; set; }
    public List<PaiementListItemViewModel> Paiements { get; set; } = new();
}

public class PaiementListItemViewModel
{
    public int IdPaiement { get; set; }
    public DateTime DatePaiement { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;
    public decimal Montant { get; set; }
    public ModePaiement ModePaiement { get; set; }
    public TypePaiement TypePaiement { get; set; }
    public string? ReferenceTransaction { get; set; }
    public bool EstAnnule { get; set; }
}

public class PaiementFormViewModel
{
    public int? IdLocation { get; set; }
    public int? IdVente { get; set; }

    [Required]
    [DataType(DataType.DateTime)]
    [Display(Name = "Date de paiement")]
    public DateTime DatePaiement { get; set; } = DateTime.Now;

    [Range(0.01, 99999999, ErrorMessage = "Le montant doit être supérieur à 0.")]
    [Display(Name = "Montant (DH)")]
    public decimal Montant { get; set; }

    [Display(Name = "Mode de paiement")]
    public ModePaiement ModePaiement { get; set; }

    [Display(Name = "Type de paiement")]
    public TypePaiement TypePaiement { get; set; }

    [StringLength(80)]
    [Display(Name = "Référence transaction")]
    public string? ReferenceTransaction { get; set; }

    public List<SelectListItem> Locations { get; set; } = new();
    public List<SelectListItem> Ventes { get; set; } = new();
    public string? Contexte { get; set; }
}

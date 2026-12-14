using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Retour;

public class RetourListViewModel
{
    public string? Recherche { get; set; }
    public List<RetourListItemViewModel> Retours { get; set; } = new();
}

public class RetourListItemViewModel
{
    public int IdRetour { get; set; }
    public int IdLocation { get; set; }
    public string Client { get; set; } = string.Empty;
    public string Moto { get; set; } = string.Empty;
    public DateTime DateRetour { get; set; }
    public decimal PenaliteRetard { get; set; }
    public decimal MontantRetenu { get; set; }
    public decimal MontantCautionRestituee { get; set; }
}

public class RetourFormViewModel
{
    [Required]
    [Display(Name = "Location")]
    public int IdLocation { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de retour")]
    public DateTime DateRetour { get; set; } = DateTime.Today;

    [Range(0, int.MaxValue)]
    [Display(Name = "Kilométrage au retour")]
    public int KilometrageRetour { get; set; }

    [Required(ErrorMessage = "L'état de la moto est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "État de la moto")]
    public string EtatMoto { get; set; } = "Bon état";

    [StringLength(1000)]
    public string? Observations { get; set; }

    [Display(Name = "Pénalité de retard (DH)")]
    [Range(0, 99999999)]
    public decimal PenaliteRetard { get; set; }

    [Display(Name = "Montant retenu (DH)")]
    [Range(0, 99999999)]
    public decimal MontantRetenu { get; set; }

    [Display(Name = "Caution restituée (DH)")]
    [Range(0, 99999999)]
    public decimal MontantCautionRestituee { get; set; }

    [Display(Name = "Mettre la moto en maintenance après retour")]
    public bool MettreEnMaintenance { get; set; }

    public List<SelectListItem> LocationsEnCours { get; set; } = new();

    // Infos affichage
    public string? ClientNom { get; set; }
    public string? MotoNom { get; set; }
    public DateTime? DateRetourPrevue { get; set; }
    public decimal CautionLocation { get; set; }
    public int PenaliteParJour { get; set; }
}

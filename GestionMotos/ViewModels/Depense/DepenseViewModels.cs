using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Depense;

public class DepenseListViewModel
{
    public string? Recherche { get; set; }
    public CategorieDepense? Categorie { get; set; }
    public List<DepenseItemViewModel> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Montant);
}

public class DepenseItemViewModel
{
    public int IdDepense { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public CategorieDepense Categorie { get; set; }
    public decimal Montant { get; set; }
    public DateTime DateDepense { get; set; }
    public string? Moto { get; set; }
    public string? Reference { get; set; }
}

public class DepenseFormViewModel
{
    public int? IdDepense { get; set; }
    [Required(ErrorMessage="Le libellé est obligatoire.")][StringLength(150)] public string Libelle { get; set; } = string.Empty;
    public CategorieDepense Categorie { get; set; } = CategorieDepense.Autre;
    [Range(0.01,99999999, ErrorMessage="Le montant doit être supérieur à 0.")][Display(Name="Montant (DH)")] public decimal Montant { get; set; }
    [Required][DataType(DataType.Date)][Display(Name="Date dépense")] public DateTime DateDepense { get; set; } = DateTime.Today;
    [StringLength(500)] public string? Description { get; set; }
    [StringLength(80)][Display(Name="Référence")] public string? Reference { get; set; }
    [Display(Name="Moto (optionnel)")] public int? IdMoto { get; set; }
    public List<SelectListItem> Motos { get; set; } = new();
}

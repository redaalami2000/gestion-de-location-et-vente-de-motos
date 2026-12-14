using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionMotos.ViewModels.Maintenance;

public class MaintenanceListViewModel
{
    public string? Recherche { get; set; }
    public StatutMaintenance? Statut { get; set; }
    public List<MaintenanceItemViewModel> Items { get; set; } = new();
}

public class MaintenanceItemViewModel
{
    public int IdMaintenance { get; set; }
    public string Moto { get; set; } = string.Empty;
    public TypeIntervention TypeIntervention { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public DateTime? DateFin { get; set; }
    public decimal Cout { get; set; }
    public StatutMaintenance Statut { get; set; }
}

public class MaintenanceFormViewModel
{
    public int? IdMaintenance { get; set; }
    [Required] [Display(Name="Moto")] public int IdMoto { get; set; }
    [Display(Name="Type d'intervention")] public TypeIntervention TypeIntervention { get; set; }
    [Required(ErrorMessage="La description est obligatoire.")][StringLength(500)] public string Description { get; set; } = string.Empty;
    [Required][DataType(DataType.Date)][Display(Name="Date début")] public DateTime DateDebut { get; set; } = DateTime.Today;
    [DataType(DataType.Date)][Display(Name="Date fin")] public DateTime? DateFin { get; set; }
    [Range(0,99999999)][Display(Name="Coût (DH)")] public decimal Cout { get; set; }
    [StringLength(120)][Display(Name="Mécanicien")] public string? Mecanicien { get; set; }
    public StatutMaintenance Statut { get; set; } = StatutMaintenance.Planifiee;
    public List<SelectListItem> Motos { get; set; } = new();
}

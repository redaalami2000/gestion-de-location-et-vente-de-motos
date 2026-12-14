using System.ComponentModel.DataAnnotations;
using GestionMotos.Models;

namespace GestionMotos.ViewModels.Moto;

public class MotoFormViewModel
{
    public int? IdMoto { get; set; }

    [Required(ErrorMessage = "La marque est obligatoire.")]
    [StringLength(60)]
    public string Marque { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le modèle est obligatoire.")]
    [StringLength(60)]
    [Display(Name = "Modèle")]
    public string Modele { get; set; } = string.Empty;

    [Range(50, 3000, ErrorMessage = "La cylindrée doit être comprise entre 50 et 3000 cm³.")]
    [Display(Name = "Cylindrée (cm³)")]
    public int Cylindree { get; set; }

    [Range(1900, 2100, ErrorMessage = "L'année est invalide.")]
    [Display(Name = "Année")]
    public int Annee { get; set; } = DateTime.Now.Year;

    [StringLength(40)]
    public string? Couleur { get; set; }

    [StringLength(30)]
    public string? Immatriculation { get; set; }

    [Required(ErrorMessage = "Le numéro de châssis est obligatoire.")]
    [StringLength(60)]
    [Display(Name = "Numéro de châssis")]
    public string NumeroChassis { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Le kilométrage ne peut pas être négatif.")]
    [Display(Name = "Kilométrage (km)")]
    public int Kilometrage { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Prix d'achat (DH)")]
    public decimal PrixAchat { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Prix de vente (DH)")]
    public decimal PrixVente { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Prix location / jour (DH)")]
    public decimal PrixLocationJour { get; set; }

    [Range(0, 99999999)]
    [Display(Name = "Caution (DH)")]
    public decimal Caution { get; set; }

    [Display(Name = "Disponible à la location")]
    public bool DisponibleLocation { get; set; }

    [Display(Name = "Disponible à la vente")]
    public bool DisponibleVente { get; set; }

    [Display(Name = "Statut technique")]
    public StatutTechnique StatutTechnique { get; set; } = StatutTechnique.Disponible;

    [Display(Name = "Photo de la moto")]
    public IFormFile? ImageFile { get; set; }

    public string? ImagePathExistante { get; set; }
    public bool EstVendue { get; set; }
}

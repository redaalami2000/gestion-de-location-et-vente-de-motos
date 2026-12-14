using System.ComponentModel.DataAnnotations;

namespace GestionMotos.ViewModels.Client;

public class ClientFormViewModel
{
    public int? IdClient { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(80)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le CIN est obligatoire.")]
    [StringLength(20)]
    [Display(Name = "CIN")]
    public string CIN { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le téléphone est obligatoire.")]
    [StringLength(30)]
    [Phone(ErrorMessage = "Numéro de téléphone invalide.")]
    [Display(Name = "Téléphone")]
    public string Telephone { get; set; } = string.Empty;

    [StringLength(120)]
    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    [StringLength(40)]
    [Display(Name = "Numéro de permis")]
    public string? NumeroPermis { get; set; }

    [StringLength(20)]
    [Display(Name = "Catégorie permis")]
    public string? CategoriePermis { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Expiration permis")]
    public DateTime? DateExpirationPermis { get; set; }
}

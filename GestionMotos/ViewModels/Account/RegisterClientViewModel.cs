using System.ComponentModel.DataAnnotations;

namespace GestionMotos.ViewModels.Account;

public class RegisterClientViewModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(80)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress]
    [StringLength(120)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    [StringLength(20)]
    [Display(Name = "CIN (optionnel)")]
    public string? CIN { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmation est obligatoire.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

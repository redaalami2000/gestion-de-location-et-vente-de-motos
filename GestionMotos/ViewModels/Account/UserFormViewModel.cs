using System.ComponentModel.DataAnnotations;

namespace GestionMotos.ViewModels.Account;

public class UserFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Nom complet")]
    public string NomComplet { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numéro de téléphone invalide.")]
    [Display(Name = "Téléphone")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Le rôle est obligatoire.")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Compte actif")]
    public bool Actif { get; set; } = true;

    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le mot de passe")]
    [Compare("Password", ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string? ConfirmPassword { get; set; }
}

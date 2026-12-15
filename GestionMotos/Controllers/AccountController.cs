using GestionMotos.Data;
using GestionMotos.Models;
using GestionMotos.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionMotos.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext context,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Client") && !User.IsInRole("Administrateur") && !User.IsInRole("Gestionnaire") && !User.IsInRole("Caissier"))
                return RedirectToAction("Index", "Portail");
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null || !user.Actif)
        {
            ModelState.AddModelError(string.Empty, "Identifiants invalides ou compte désactivé.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            _logger.LogInformation("Utilisateur connecté: {Email}", user.Email);
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Client") && !roles.Contains("Administrateur") && !roles.Contains("Gestionnaire") && !roles.Contains("Caissier"))
                return RedirectToAction("Index", "Portail");

            return RedirectToAction("Index", "Dashboard");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Compte temporairement verrouillé. Réessayez plus tard.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Identifiants invalides.");
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Portail");
        return View(new RegisterClientViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterClientViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing != null)
        {
            ModelState.AddModelError(nameof(model.Email), "Un compte avec cet e-mail existe déjà.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            NomComplet = (model.Prenom + " " + model.Nom).Trim(),
            PhoneNumber = model.Telephone?.Trim(),
            Actif = true,
            EmailConfirmed = true,
            DateCreation = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(model);
        }

        if (!await _roleManager.RoleExistsAsync("Client"))
            await _roleManager.CreateAsync(new IdentityRole("Client"));
        await _userManager.AddToRoleAsync(user, "Client");

        var cin = string.IsNullOrWhiteSpace(model.CIN) ? ("WEB-" + Guid.NewGuid().ToString("N")[..8].ToUpper()) : model.CIN.Trim().ToUpperInvariant();
        var cinExists = await _context.Clients.AnyAsync(c => c.CIN.ToUpper() == cin);
        if (cinExists) cin = cin + "-" + Guid.NewGuid().ToString("N")[..4].ToUpper();

        _context.Clients.Add(new Client
        {
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            CIN = cin,
            Telephone = (model.Telephone ?? "0000000000").Trim(),
            Email = model.Email.Trim(),
            Adresse = model.Adresse?.Trim(),
            DateInscription = DateTime.Now,
            EstArchive = false
        });
        await _context.SaveChangesAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Portail");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [Authorize(Roles = "Administrateur")]
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.OrderBy(u => u.NomComplet).ToListAsync();
        var items = new List<UserListItemViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            items.Add(new UserListItemViewModel
            {
                Id = user.Id,
                NomComplet = user.NomComplet,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Role = roles.FirstOrDefault() ?? "-",
                Actif = user.Actif,
                DateCreation = user.DateCreation
            });
        }

        return View(items);
    }

    [Authorize(Roles = "Administrateur")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await ChargerRolesAsync();
        return View(new UserFormViewModel { Actif = true });
    }

    [Authorize(Roles = "Administrateur")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        await ChargerRolesAsync();
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Le mot de passe est obligatoire pour un nouveau compte.");

        if (!await _roleManager.RoleExistsAsync(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Rôle invalide.");

        if (!ModelState.IsValid)
            return View(model);

        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing != null)
        {
            ModelState.AddModelError(nameof(model.Email), "Un utilisateur avec cet e-mail existe déjà.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            NomComplet = model.NomComplet.Trim(),
            Actif = model.Actif,
            EmailConfirmed = true,
            DateCreation = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);
        TempData["Success"] = "Utilisateur créé avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrateur")]
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles = await _userManager.GetRolesAsync(user);
        await ChargerRolesAsync();
        return View(new UserFormViewModel
        {
            Id = user.Id,
            NomComplet = user.NomComplet,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = roles.FirstOrDefault() ?? string.Empty,
            Actif = user.Actif
        });
    }

    [Authorize(Roles = "Administrateur")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserFormViewModel model)
    {
        await ChargerRolesAsync();
        if (string.IsNullOrWhiteSpace(model.Id)) return NotFound();

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user == null) return NotFound();

        if (!await _roleManager.RoleExistsAsync(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Rôle invalide.");

        // Password not required on edit
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.Remove(nameof(model.Password));
            ModelState.Remove(nameof(model.ConfirmPassword));
        }

        if (!ModelState.IsValid)
            return View(model);

        var emailOwner = await _userManager.FindByEmailAsync(model.Email);
        if (emailOwner != null && emailOwner.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Email), "Un autre utilisateur utilise déjà cet e-mail.");
            return View(model);
        }

        user.NomComplet = model.NomComplet.Trim();
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.Actif = model.Actif;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            foreach (var error in updateResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role))
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, model.Role);
        }

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!passResult.Succeeded)
            {
                foreach (var error in passResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }
        }

        // Prevent admin from disabling themselves accidentally
        if (User.Identity?.Name == user.UserName && !user.Actif)
        {
            user.Actif = true;
            await _userManager.UpdateAsync(user);
            TempData["Error"] = "Vous ne pouvez pas désactiver votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Utilisateur modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrateur")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActif(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (User.Identity?.Name == user.UserName)
        {
            TempData["Error"] = "Vous ne pouvez pas désactiver votre propre compte.";
            return RedirectToAction(nameof(Index));
        }

        user.Actif = !user.Actif;
        await _userManager.UpdateAsync(user);

        if (!user.Actif)
        {
            // Invalidate security stamp to force sign-out on next request
            await _userManager.UpdateSecurityStampAsync(user);
        }

        TempData["Success"] = user.Actif ? "Compte activé." : "Compte désactivé.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ChargerRolesAsync()
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
        ViewBag.Roles = new SelectList(roles);
    }
}

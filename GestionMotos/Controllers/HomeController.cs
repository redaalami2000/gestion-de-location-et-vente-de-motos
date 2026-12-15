using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using GestionMotos.Models;

namespace GestionMotos.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Client") && !User.IsInRole("Administrateur") && !User.IsInRole("Gestionnaire") && !User.IsInRole("Caissier"))
                return RedirectToAction("Index", "Portail");
            return RedirectToAction("Index", "Dashboard");
        }
        return RedirectToAction("Index", "Portail");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

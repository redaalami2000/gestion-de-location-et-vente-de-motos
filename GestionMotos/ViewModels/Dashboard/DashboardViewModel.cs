namespace GestionMotos.ViewModels.Dashboard;

public class DashboardViewModel
{
    public string Periode { get; set; } = "mois"; // mois, annee, tout
    public int TotalMotos { get; set; }
    public int MotosDisponibles { get; set; }
    public int MotosVendues { get; set; }
    public int MotosEnMaintenance { get; set; }
    public int TotalClients { get; set; }
    public int LocationsEnCours { get; set; }
    public int LocationsEnRetard { get; set; }
    public int ReservationsEnAttente { get; set; }
    public decimal ChiffreAffairesVentes { get; set; }
    public decimal ChiffreAffairesLocations { get; set; }
    public decimal TotalEncaisse { get; set; }
    public decimal TotalDepenses { get; set; }
    public decimal ResultatNet => TotalEncaisse - TotalDepenses;
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartPaiements { get; set; } = new();
    public List<decimal> ChartDepenses { get; set; } = new();
    public List<RecentItem> DerniersPaiements { get; set; } = new();
    public List<RecentItem> DernieresLocations { get; set; } = new();
}

public class RecentItem
{
    public string Titre { get; set; } = string.Empty;
    public string SousTitre { get; set; } = string.Empty;
    public string Montant { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Badge { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;
}

using GestionMotos.Models;

namespace GestionMotos.ViewModels.Client;

public class ClientDetailsViewModel
{
    public int IdClient { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string NomComplet => $"{Prenom} {Nom}";
    public string CIN { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Adresse { get; set; }
    public DateTime DateInscription { get; set; }
    public string? NumeroPermis { get; set; }
    public string? CategoriePermis { get; set; }
    public DateTime? DateExpirationPermis { get; set; }
    public bool EstArchive { get; set; }

    public List<ClientLocationItem> Locations { get; set; } = new();
    public List<ClientVenteItem> Ventes { get; set; } = new();
    public List<ClientPaiementItem> Paiements { get; set; } = new();
}

public class ClientLocationItem
{
    public int IdLocation { get; set; }
    public string Moto { get; set; } = string.Empty;
    public DateTime DateLocation { get; set; }
    public DateTime DateRetourPrevue { get; set; }
    public decimal MontantTotal { get; set; }
    public StatutLocation Statut { get; set; }
}

public class ClientVenteItem
{
    public int IdVente { get; set; }
    public string Moto { get; set; } = string.Empty;
    public DateTime DateVente { get; set; }
    public decimal MontantFinal { get; set; }
    public StatutVente Statut { get; set; }
}

public class ClientPaiementItem
{
    public int IdPaiement { get; set; }
    public DateTime DatePaiement { get; set; }
    public decimal Montant { get; set; }
    public ModePaiement ModePaiement { get; set; }
    public TypePaiement TypePaiement { get; set; }
    public string Source { get; set; } = string.Empty;
}

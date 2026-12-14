namespace GestionMotos.ViewModels.Client;

public class ClientListViewModel
{
    public string? Recherche { get; set; }
    public bool AfficherArchives { get; set; }
    public List<ClientListItemViewModel> Clients { get; set; } = new();
}

public class ClientListItemViewModel
{
    public int IdClient { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string CIN { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime DateInscription { get; set; }
    public bool EstArchive { get; set; }
    public int NbLocations { get; set; }
    public int NbVentes { get; set; }
}

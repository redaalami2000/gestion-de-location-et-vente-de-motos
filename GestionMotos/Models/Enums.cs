namespace GestionMotos.Models;

public enum StatutTechnique
{
    Disponible = 0,
    EnMaintenance = 1,
    Indisponible = 2
}

public enum StatutReservation
{
    EnAttente = 0,
    Confirmee = 1,
    Annulee = 2,
    ConvertieEnLocation = 3,
    Expiree = 4
}

public enum StatutLocation
{
    EnCours = 0,
    Terminee = 1,
    EnRetard = 2,
    Annulee = 3
}

public enum StatutVente
{
    Confirmee = 0,
    Annulee = 1,
    EnAttente = 2
}

public enum ModePaiement
{
    Especes = 0,
    CarteBancaire = 1,
    Virement = 2,
    Autre = 3
}

public enum TypePaiement
{
    Avance = 0,
    Solde = 1,
    Caution = 2,
    Penalite = 3,
    Remboursement = 4,
    RestitutionCaution = 5
}

public enum TypeIntervention
{
    Vidange = 0,
    Pneus = 1,
    Freins = 2,
    Batterie = 3,
    Reparation = 4,
    Revision = 5,
    Autre = 6
}

public enum StatutMaintenance
{
    Planifiee = 0,
    EnCours = 1,
    Terminee = 2,
    Annulee = 3
}

public enum CategorieDepense
{
    Maintenance = 0,
    Assurance = 1,
    Carburant = 2,
    Achat = 3,
    Fournitures = 4,
    Autre = 5
}

public enum TypeDocument
{
    FactureVente = 0,
    ContratLocation = 1,
    RecuPaiement = 2,
    RecuRestitutionCaution = 3,
    RapportLocation = 4,
    RapportVente = 5
}

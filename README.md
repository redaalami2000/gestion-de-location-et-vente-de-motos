# GestionMotos — Application de gestion (location & vente de motos)

Application web ASP.NET Core MVC (C# / .NET 10) pour gérer une activité de **location et vente de motos** : motos, clients, réservations, locations, retours, ventes, paiements, maintenance, dépenses, documents PDF et tableau de bord.

## Stack technique
- **Backend** : C# / ASP.NET Core MVC (.NET 10)
- **Base de données** : SQL Server (LocalDB en développement) + **EF Core** (Code First, migrations)
- **Authentification** : ASP.NET Core Identity (rôles : `Administrateur`, `Gestionnaire`, `Caissier`)
- **Frontend** : Razor Views, Bootstrap 5, Bootstrap Icons, JavaScript natif, Chart.js
- **PDF** : QuestPDF (Community)

## Fonctionnalités principales
- **Authentification & rôles** : connexion, déconnexion, gestion des utilisateurs (admin), comptes actifs/inactifs.
- **Motos** : CRUD manuel, recherche/filtres, archivage/restauration, photo, statuts disponibilité/technique.
- **Clients** : CRUD manuel, recherche, archivage/restauration, historique locations/réservations/ventes.
- **Réservations** : création/modification/confirmation/annulation, contrôle des chevauchements.
- **Locations** : création directe ou depuis réservation confirmée, calcul durée/montant, caution séparée, annulation, détail.
- **Retours** : enregistrement du retour, pénalité de retard configurable, retenue caution, restitution caution, clôture transactionnelle.
- **Ventes** : vente confirmée, remise/montant final, blocage si moto déjà vendue ou en location, solde paiement.
- **Paiements** : paiements liés à une location **ou** une vente (XOR), avance/solde/caution/pénalité/remboursement, annulation traçable (pas de suppression destructive).
- **Maintenance / Dépenses** : suivi des interventions et dépenses.
- **Documents PDF** : facture de vente, contrat de location, reçu de paiement, rapport d'activité.
- **Dashboard** : KPI réels SQL + graphique Chart.js + filtres période (jour/semaine/mois/année/personnalisée).

## Règles métier implémentées (exemples)
- Pas de location/vente d'une moto déjà vendue.
- Pas de chevauchement de locations/réservations pour une même moto.
- Caution séparée du chiffre d'affaires location.
- Pénalité de retard configurable (`ReglesMetier:PenaliteRetardParJour`).
- Paiement lié à une location **ou** une vente (contrainte DB + validation service).
- Contrôle du dépassement du solde (avance/solde/pénalité).
- Numéros de documents PDF uniques.

## Structure du projet
- `GestionMotos/` : application web MVC
  - `Controllers/` : contrôleurs MVC (manuels)
  - `Models/` : entités EF Core + enums
  - `Data/` : `ApplicationDbContext`, `SeedData`, migrations
  - `Services/` : logique métier (interfaces + implémentations)
  - `ViewModels/` : ViewModels par module
  - `Views/` : vues Razor (manuelles)
  - `wwwroot/` : CSS/JS/images statiques + documents PDF générés
- `GestionMotos.Tests/` : tests xUnit (règles métier de base)

## Prérequis
- .NET SDK 10.0+
- SQL Server LocalDB (ou SQL Server)
- (Optionnel) `dotnet-ef` pour gérer les migrations

## Configuration
La configuration se trouve dans `GestionMotos/appsettings.json` (et `appsettings.Development.json`).

### Connexion SQL Server
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=GestionMotosDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### Règles métier / entreprise
- `Entreprise:*` : informations utilisées sur les PDF
- `ReglesMetier:PenaliteRetardParJour` : pénalité par jour de retard (DH)
- `ReglesMetier:Devise` : `DH`

### Compte admin (seed)
Au démarrage, l'application crée les rôles et un compte admin si configuré (`AdminSeed`).
En développement (`appsettings.Development.json`) :
- Email : `admin@gestionmotos.local`
- Mot de passe : `Admin@12345`

> Changez ces identifiants en environnement réel.

## Lancer le projet
Depuis la racine de la solution :

```bash
dotnet restore
dotnet build GestionMotos.slnx
dotnet run --project GestionMotos/GestionMotos.csproj
```

Puis ouvrir l'URL affichée (ex. `https://localhost:xxxx`).

## Base de données / migrations EF Core
La migration initiale est déjà présente (`GestionMotos/Migrations/20261214181058_InitialCreate.cs`).

Appliquer les migrations :
```bash
dotnet ef database update --project GestionMotos --startup-project GestionMotos
```

Créer une nouvelle migration (si le modèle évolue) :
```bash
dotnet ef migrations add NomMigration --project GestionMotos --startup-project GestionMotos
```

## Tests
```bash
dotnet test GestionMotos.slnx
```

Les tests inclus couvrent des règles métier critiques (vente d'une moto déjà vendue, dépassement de solde paiement, blocage de chevauchement location/réservation, etc.).

## Notes
- Aucune fonctionnalité CRUD métier n'a été générée par scaffolding ; les contrôleurs/vues/services ont été écrits manuellement.
- Les documents PDF sont générés dans `wwwroot/documents/`.
- Pour la production : configurer une vraie base SQL Server, des secrets sécurisés, et des identifiants admin forts.

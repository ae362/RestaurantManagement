# RestaurantManagement — ASP.NET Core & EF Core Operations Platform

Web-based restaurant operations and back-office system built with **C#**, **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core**, and **SQL Server**. The application handles floor-plan table allocation, reservations, transactional order processing, kitchen ticket workflows, recipe-level inventory deduction, staff scheduling, and PDF invoice generation.

## Tech Stack

- **Runtime & Framework:** .NET 10, ASP.NET Core MVC (`ControllersWithViews`)
- **Data Access & Persistence:** Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`), Code-First Migrations, startup schema migration and idempotent seeding (`DbSeeder`)
- **Authentication & Security:** Cookie authentication with sliding 8-hour sessions, role-based access control (`GERANT`, `SERVEUR`, `CUISINIER`, `CAISSIER`), and `BCrypt.Net-Next` password hashing
- **Document Export:** `QuestPDF` for server-side PDF invoice rendering

## Domain Architecture & Transactional Rules

```text
DOTNET/
├── Class_Diagram/Class_Diagram.pdf       # Domain class specification
├── UML_Diagram/UML_Diagram.pdf           # Use-case and sequence diagrams
└── RestaurantManagement/
    ├── Controllers/                      # Account, Commandes, Cuisine, Factures, Home, Personnel, Reservations, Stocks
    ├── Data/
    │   ├── AppDbContext.cs               # 13 DbSets, composite keys, unique indexes, cascade/restrict delete rules
    │   └── DbSeeder.cs                   # Initial reference data and role accounts
    ├── Migrations/                       # EF Core SQL Server schema migrations
    ├── Models/                           # Employe, Planning, Tache, TableRestaurant, Reservation, Commande,
    │                                     # LigneCommande, Plat, CompositionPlat, Ingredient, MouvementStock,
    │                                     # Promotion, Facture, Enums
    ├── Services/
    │   ├── CommandeService.cs            # Transactional order validation, stock deduction, dish availability updates
    │   ├── ReservationService.cs         # Table conflict checks and reservation state transitions
    │   └── FactureService.cs             # Tax/promotion calculation and PDF invoice generation
    └── Views/                            # Razor views per operational module + interactive floor-plan blueprint
```

### Key Engineering Details

- **Transactional Bill-of-Materials Stock Deduction (`CommandeService`):** Order validation executes inside an explicit database transaction (`BeginTransactionAsync`). Each dish (`Plat`) maps to required raw ingredients via a composite-key join entity (`CompositionPlat`). Before committing an order, total ingredient requirements are aggregated and verified against current stock; unit prices (`PrixUnitaireApplique`) are snapshotted on each line item, `SORTIE_VENTE` ledger entries are written to `MouvementsStock`, low-stock threshold alerts are returned, and any menu item whose remaining ingredients fall below recipe requirements is automatically marked unavailable.
- **Referential Integrity (`AppDbContext`):** Enforces unique database indexes on employee email, table number, ticket number (`CMD-YYYY-NNNN`), promotion code, and invoice number, with explicit `DeleteBehavior.Restrict` rules preventing accidental deletion of referenced dishes, ingredients, or staff records tied to historical orders.
- **Operational Workflows:** Separate views and controller actions for dining-room floor status (`LIBRE`, `RESERVEE`, `OCCUPEE`, `A_NETTOYER`), kitchen preparation states (`EN_ATTENTE`, `EN_PREPARATION`, `PRETE`, `SERVIE`, `PAYEE`, `ANNULEE`), inventory movements, staff shifts/tasks, and billing (`ESPECES`, `CARTE_BANCAIRE`, `MOBILE`).

## Local Setup

### Prerequisites

- .NET 10 SDK
- SQL Server LocalDB (included with Visual Studio) or a SQL Server instance

### Configuration & Execution

1. Review the SQL Server connection string in `RestaurantManagement/appsettings.json` (defaults to `(localdb)\mssqllocaldb` using Windows Authentication; override locally via `appsettings.Development.json` or environment variables if targeting a standalone SQL Server instance):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=RestaurantManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

2. Build and run the application (pending EF Core migrations and seed data are applied automatically on first startup):

```bash
cd RestaurantManagement
dotnet restore
dotnet build
dotnet run
```

3. Open `https://localhost:7126` (or the HTTP port printed by Kestrel).

## Design Documentation

- Class Diagram: [`Class_Diagram/Class_Diagram.pdf`](Class_Diagram/Class_Diagram.pdf)
- UML Diagrams: [`UML_Diagram/UML_Diagram.pdf`](UML_Diagram/UML_Diagram.pdf)

# TP2

Projet repris du TP1 (`ASPCoreFirstApp`, .NET 10), avec Entity Framework Core 10.0.13 et SQL Server LocalDB.

Packages :

```bash
dotnet add package Microsoft.EntityFrameworkCore --version 10.0.13
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.13
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 10.0.13
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 10.0.13
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design --version 10.0.2
dotnet add package MongoDB.Driver
```

La version 11 d'EF Core ne cible que .NET 11, d'où la version 10.0.13.

Lancement (MongoDB doit être démarré) :

```bash
cd ASPCoreFirstApp
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

Puis ouvrir `http://localhost:5144/Movie` et `http://localhost:5144/Genre`.

## I. Code First : configuration et migrations

### Modèles

[Movie](ASPCoreFirstApp/Models/Movie.cs), [Genre](ASPCoreFirstApp/Models/Genre.cs) et [Customer](ASPCoreFirstApp/Models/Customer.cs), avec `Id` et `Name`. `Name` est un `string` non nullable, donc la colonne est `NOT NULL`. EF reconnaît `Id` comme clé primaire par convention.

### Chaîne de connexion et contexte

- La chaîne `DefaultConnection` est dans [appsettings.json](ASPCoreFirstApp/appsettings.json) : LocalDB, base `CinemaDb`.
- [ApplicationDbContext](ASPCoreFirstApp/Data/ApplicationDbContext.cs) fait le lien entre le code et la base : chaque `DbSet` devient une table.
- Il est enregistré dans [Program.cs:11](ASPCoreFirstApp/Program.cs#L11) avec `AddDbContext`. Les contrôleurs le reçoivent ensuite par leur constructeur (injection de dépendances).

### Migrations

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

`migrations add` écrit un plan en C# dans `Migrations/` sans toucher la base. `database update` le traduit en SQL et l'exécute, puis l'enregistre dans `__EFMigrationsHistory` pour ne pas le rejouer.

### Données initiales

Les genres Action, Drame et Comédie sont ajoutés avec `HasData` dans `OnModelCreating` ([ApplicationDbContext.cs:18-27](ASPCoreFirstApp/Data/ApplicationDbContext.cs#L18-L27)), puis la migration `SeedGenres`. Avec `HasData`, les `Id` sont donnés à la main : EF s'en sert pour savoir quelle ligne existe déjà.

## II. Contrôleurs et vues

### MovieController

La liste `static` du TP1 est remplacée par la base. Le contrôleur reçoit `ApplicationDbContext` dans son constructeur ([MovieController.cs:13-16](ASPCoreFirstApp/Controllers/MovieController.cs#L13-L16)). `Index` et `Details` sont en `async` avec `ToListAsync` et `FirstOrDefaultAsync` : le serveur ne reste pas bloqué pendant que la base répond. `AsNoTracking()` est utilisé quand on ne fait que lire.

### GenreController

[GenreController.cs](ASPCoreFirstApp/Controllers/GenreController.cs), avec le contexte injecté. Les vues [Index](ASPCoreFirstApp/Views/Genre/Index.cshtml) et [Create](ASPCoreFirstApp/Views/Genre/Create.cshtml) sont générées par scaffolding :

```bash
dotnet aspnet-codegenerator view Index List -m Genre -dc ApplicationDbContext -outDir Views/Genre -udl
dotnet aspnet-codegenerator view Create Create -m Genre -dc ApplicationDbContext -outDir Views/Genre -udl
```

Le scaffolding lit le modèle et le contexte, pas le contrôleur. Il avait ajouté des liens Edit, Details et Delete, que j'ai retirés car ces actions n'existent pas pour les genres.

Sécurité du `Create` (POST) :
- `[ValidateAntiForgeryToken]` refuse un formulaire envoyé depuis un autre site (CSRF) ; le jeton est ajouté par `<form asp-action>` ;
- `[Bind("Name")]` n'accepte que le champ `Name` (protection contre le sur-postage) ;
- la protection contre le XSS vient de l'encodage HTML de Razor.

## C'est à vous

### 1. Relation Genre – Movie

`Movie` a une clé étrangère `GenreId` et une propriété `Genre` ; `Genre` a une collection `Movies` ([Movie.cs](ASPCoreFirstApp/Models/Movie.cs), [Genre.cs](ASPCoreFirstApp/Models/Genre.cs)). EF reconnaît la relation par les noms. Migration `AddGenreToMovie`.

Problème rencontré : la table `Movies` contenait déjà 4 films. La migration leur donnait `GenreId = 0`, qui n'existe pas dans `Genres`, et SQL Server refusait la clé étrangère. J'ai mis `defaultValue: 1` dans la migration avant de l'appliquer.

### 2. CRUD complet de Movie

[MovieController.cs](ASPCoreFirstApp/Controllers/MovieController.cs) :
- `Index`, `Details` et `Delete` utilisent `Include(m => m.Genre)` pour charger le genre (un `JOIN` en SQL), sinon `Genre` est `null` ;
- `Create` et `Edit` remplissent la liste déroulante des genres avec `new SelectList(_db.Genres, "Id", "Name")` dans `ViewData["GenreId"]` ([ligne 79](ASPCoreFirstApp/Controllers/MovieController.cs#L79)) ;
- `Edit` (POST) vérifie que l'`Id` de l'URL et celui du formulaire sont identiques ([ligne 113](ASPCoreFirstApp/Controllers/MovieController.cs#L113)) ;
- `Delete` affiche une confirmation (GET), puis supprime (POST). Les deux méthodes ont les mêmes paramètres, donc le POST s'appelle `DeleteConfirmed` avec `[ActionName("Delete")]` ([ligne 146](ASPCoreFirstApp/Controllers/MovieController.cs#L146)).

Les vues [Create](ASPCoreFirstApp/Views/Movie/Create.cshtml), [Edit](ASPCoreFirstApp/Views/Movie/Edit.cshtml) et [Delete](ASPCoreFirstApp/Views/Movie/Delete.cshtml) sont générées par scaffolding. Dans `Delete`, j'affiche `Genre.Name` au lieu de `Genre.Id`.

### 3. Tri dynamique et pagination

`Index(string? sortOrder, int page = 1, int pageSize = 5)` ([MovieController.cs:20-58](ASPCoreFirstApp/Controllers/MovieController.cs#L20-L58)) :
- la requête reste un `IQueryable` : le tri et la pagination sont faits par SQL Server, qui ne renvoie que la page demandée ;
- le tri par ID, nom ou genre est choisi avec un `switch` ;
- `Skip((page - 1) * pageSize).Take(pageSize)` donne la page, et `Math.Clamp` évite une page hors limites ;
- un clic sur un en-tête inverse le tri ([ligne 52](ASPCoreFirstApp/Controllers/MovieController.cs#L52)).

Dans [Index.cshtml](ASPCoreFirstApp/Views/Movie/Index.cshtml#L93-L103), les liens Précédent et Suivant gardent le tri. Je n'ai pas pu appeler la variable `page`, car `@page` est une directive Razor.

Test : `/Movie?sortOrder=name&page=2&pageSize=3`.

## Partie avancée

### 1. Un deuxième DbContext

- [RentalDbContext](ASPCoreFirstApp/Data/RentalDbContext.cs) contient `Customers` et `Rentals` ([Rental](ASPCoreFirstApp/Models/Rental.cs)), dans le schéma `rental`, sur une autre base : `RentalDb` (`DefaultConnection2`).
- `IsAvailable` a été ajouté à `Movie` avec la migration `AddIsAvailableToMovie`.
- Les deux contextes sont enregistrés dans [Program.cs:11-16](ASPCoreFirstApp/Program.cs#L11-L16).

```bash
dotnet ef migrations add AddIsAvailableToMovie --context ApplicationDbContext
dotnet ef migrations add InitialRental --context RentalDbContext --output-dir Migrations/Rental
```

Ce que j'ai observé :
- avec deux contextes, `--context` est obligatoire dans chaque commande `dotnet ef` ;
- chaque base a ses propres migrations et son propre `__EFMigrationsHistory` ;
- `DbContextOptions<RentalDbContext>` doit être générique, sinon les deux contextes ne savent pas quelles options sont les leurs ;
- `Rental.MovieId` ne peut pas être une clé étrangère, car `Movies` est dans une autre base. C'est une référence logique, que le code doit vérifier ;
- une location modifie deux bases, sans transaction commune : si la deuxième écriture échoue, la première n'est pas annulée ;
- les films existants ont reçu `IsAvailable = false` (valeur par défaut SQL), pas le `= true` du C#. Je les ai corrigés avec un `UPDATE`.

### 2. MongoDB pour les avis

- [Review](ASPCoreFirstApp/Models/Review.cs) est un document avec un `ObjectId`, une note, un commentaire et une liste de `Tags`.
- [ReviewService](ASPCoreFirstApp/Services/ReviewService.cs) lit les avis d'un film, insère un avis et calcule la moyenne. Il est enregistré en singleton ([Program.cs:18](ASPCoreFirstApp/Program.cs#L18)), car le `MongoClient` est fait pour être réutilisé.
- Test : `/Review/Demo/1` insère un avis puis affiche les avis du film 1 et leur moyenne en JSON ([ReviewController](ASPCoreFirstApp/Controllers/ReviewController.cs)).

Changements notés par rapport à SQL Server :

| | SQL Server (EF Core) | MongoDB |
|---|---|---|
| Schéma | fixe, défini à l'avance | libre, chaque document peut avoir des champs différents |
| Migrations | obligatoires | aucune : la base et la collection sont créées au premier insert |
| Relations | clés étrangères, `Include` (JOIN) | pas de JOIN : on imbrique (Tags) ou on garde un `MovieId` |
| Transactions | sur plusieurs tables | limitées (replica set nécessaire), et aucune entre SQL Server et MongoDB |
| Identifiant | `int` auto-incrémenté | `ObjectId` généré par MongoDB |
| Outils | DbContext, LINQ traduit en SQL | `MongoClient`, `IMongoCollection`, `Find` |

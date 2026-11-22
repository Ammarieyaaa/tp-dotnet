# TP3

Suite du TP2 : le projet `ASPCoreFirstApp` a été copié depuis le TP2. Le TP3 a ses propres bases (`CinemaDb_TP3`, `RentalDb_TP3`, `CinemaReviews_TP3`) pour ne pas modifier celles du TP2.

Lancement (MongoDB doit être démarré) :

```bash
cd ASPCoreFirstApp
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

Puis ouvrir `http://localhost:5144/Movie` et `http://localhost:5144/Customer`.

## 1. Finalisation des bases de données

- `Customer` appartient au contexte de location. Chez moi, il n'était déjà pas dans `ApplicationDbContext` (je l'avais mis dans `RentalDbContext` au TP2).
- Nouvelles entités de location : [MembershipType](ASPCoreFirstApp/Models/MembershipType.cs), [Customer](ASPCoreFirstApp/Models/Customer.cs) (email, abonnement, locations) et [Rental](ASPCoreFirstApp/Models/Rental.cs), qui a maintenant sa navigation vers `Customer`.
- `Rental.MovieId` reste une référence logique, sans navigation, car `Movie` est dans une autre base.
- Les migrations sont rangées dans `Migrations/Catalog` et `Migrations/Rental`. Avec deux contextes, `--context` est obligatoire dans chaque commande `dotnet ef`.

### Relations et DeleteBehavior

Les relations 1–N sont écrites en API Fluent ([RentalDbContext.cs:14-32](ASPCoreFirstApp/Data/RentalDbContext.cs#L14-L32), [ApplicationDbContext.cs:19-29](ASPCoreFirstApp/Data/ApplicationDbContext.cs#L19-L29)). Par convention, EF trouve déjà la relation grâce aux noms (`MembershipTypeId` + `MembershipType`). L'API Fluent permet en plus de choisir le `DeleteBehavior`.

J'ai choisi `Restrict` partout, au lieu de `Cascade` (le défaut pour une clé obligatoire) :
- un type d'abonnement encore utilisé par des clients ne peut pas être supprimé ;
- supprimer un client n'efface pas l'historique de ses locations ;
- un genre qui contient des films ne peut pas être supprimé.

Dans SQL Server, `Restrict` apparaît comme `NO ACTION` : la suppression est refusée.

## 2. Clients : affichage et formulaire d'ajout

### Index

[CustomerController.Index](ASPCoreFirstApp/Controllers/CustomerController.cs#L19-L47) utilise `RentalDbContext` injecté, avec deux solutions :
- `Include(c => c.MembershipType)` : charge les objets entiers ;
- `Select` vers [CustomerListItemViewModel](ASPCoreFirstApp/ViewModels/CustomerListItemViewModel.cs) : ne lit que les colonnes affichées. C'est celle-ci que la page affiche.

Le SQL des deux solutions est affiché en bas de la page avec `ToQueryString()` :

```sql
-- Include
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]

-- Select vers un ViewModel
SELECT [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

Ce que je remarque : les deux font le même `JOIN`, mais `Include` lit toutes les colonnes des deux tables (7), alors que le `Select` ne lit que les 4 colonnes utiles. Le `Select` transfère moins de données et ne crée pas d'entités.

Effet de `AsNoTracking()` : EF ne garde pas les objets lus dans son suivi des modifications. La requête SQL est la même, mais la lecture est plus rapide et utilise moins de mémoire. On l'utilise quand on ne fait qu'afficher. Avec un `Select` vers un ViewModel, il n'y a de toute façon pas d'entité à suivre.

### Create

[CustomerController.Create](ASPCoreFirstApp/Controllers/CustomerController.cs#L50-L86) : la liste des abonnements est chargée par `LoadMemberships()`. J'ai ajouté `[Bind("Name,Email,MembershipTypeId")]` contre le sur-postage.

Dans la branche `!ModelState.IsValid`, `ViewBag.Errors` récupère tous les messages d'erreur, affichés en liste en haut du formulaire ([Create.cshtml:9-19](ASPCoreFirstApp/Views/Customer/Create.cshtml#L9-L19)). Exemple avec un nom vide, un email faux et un abonnement `abc` :
- `The Name field is required.` : erreur de validation (`[Required]`) ;
- `The Email field is not a valid e-mail address.` : erreur de validation (`[EmailAddress]`) ;
- `The value 'abc' is not valid for MembershipTypeId.` : erreur de liaison (du texte dans un champ `int`).

`ModelState` réunit donc les deux sortes d'erreurs, et le formulaire est réaffiché avec les valeurs saisies.

## 3. Seed Data

- Les genres viennent de [Data/Seed/genres.json](ASPCoreFirstApp/Data/Seed/genres.json), lu dans `OnModelCreating` ([ApplicationDbContext.cs:31-39](ASPCoreFirstApp/Data/ApplicationDbContext.cs#L31-L39)). Le `.csproj` copie le fichier dans `bin/`, sinon la lecture échoue.
- Comme les identifiants du JSON sont des `Guid`, `Genre.Id` et `Movie.GenreId` sont passés en `Guid`.
- Films semés : Inception, Gladiator et Interstellar. Abonnements : Standard, Premium et Gold. Clients : Amal Ben Salah et Youssef Trabelsi ([RentalDbContext.cs:35-43](ASPCoreFirstApp/Data/RentalDbContext.cs#L35-L43)). Chaque contexte sème ses propres tables.

Règles respectées :
- clés primaires explicites, même pour un `int` auto-incrémenté ;
- seulement les clés étrangères, jamais les navigations. Pour les genres, je passe `new { g.Id, g.Name }` sans la collection `Movies` ;
- identifiants stables : les `Guid` sont recopiés du JSON, jamais `Guid.NewGuid()`.

Dans l'énoncé, `var Science-fiction` n'est pas un nom de variable valide en C# (le tiret) : je l'ai appelée `scienceFiction`.

Problème rencontré : SQL Server ne sait pas transformer une clé `int` auto-incrémentée en `Guid` par une migration. Comme le TP3 a sa propre base, j'ai repris l'historique du catalogue : `CatalogV2` crée le schéma avec les `Guid`, puis `SeedCatalog` ajoute les données.

```bash
dotnet ef migrations add SeedCatalog --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add SeedRental  --context RentalDbContext      --output-dir Migrations/Rental
```

## 4. Gestion d'un film

### 4.1 Ajout d'un film

- [Movie](ASPCoreFirstApp/Models/Movie.cs) : `[Required]` et `[StringLength(100, MinimumLength = 2)]`, avec les messages d'erreur en français.
- `IsAvailable` est mis à `true` dans le contrôleur, il n'est pas saisi ([MovieController.cs:166](ASPCoreFirstApp/Controllers/MovieController.cs#L166)).
- `[ValidateAntiForgeryToken]` et redirection vers `Index` après l'ajout.
- La liste des films affiche le nom du genre (avec `Include`), pas son `Guid`.

J'ai aussi corrigé `Edit` : avec `Update(movie)`, `IsAvailable` reprenait sa valeur par défaut, et un film loué redevenait disponible. Maintenant le film est rechargé et seuls le nom et le genre sont modifiés ([MovieController.cs:201-212](ASPCoreFirstApp/Controllers/MovieController.cs#L201-L212)).

### 4.2 Location d'un film (deux bases)

[RentalService](ASPCoreFirstApp/Services/RentalService.cs) modifie deux bases :
1. catalogue : `Movie.IsAvailable = false` ;
2. location : une nouvelle ligne `Rental`.

Il n'y a pas de transaction commune aux deux bases : l'opération n'est pas atomique. Je l'ai sécurisée de deux façons :
- **concurrence optimiste** : `Movie` a une colonne `[Timestamp] RowVersion`. L'`UPDATE` vérifie que la ligne n'a pas changé depuis la lecture. Si deux personnes louent le même film en même temps, la deuxième reçoit `DbUpdateConcurrencyException` et un message d'erreur ([RentalService.cs:48](ASPCoreFirstApp/Services/RentalService.cs#L48)) ;
- **compensation** : si l'enregistrement de la location échoue, le film est remis disponible à la main ([RentalService.cs:64-69](ASPCoreFirstApp/Services/RentalService.cs#L64-L69)).

Le service est enregistré en `Scoped`, comme les deux `DbContext` qu'il utilise ([Program.cs:21](ASPCoreFirstApp/Program.cs#L21)).

L'action `Rent` (POST, anti-falsification) appelle le service ([MovieController.cs:102](ASPCoreFirstApp/Controllers/MovieController.cs#L102)). Le message de réussite ou d'erreur passe par `TempData`, qui survit à la redirection. Dans [Details.cshtml](ASPCoreFirstApp/Views/Movie/Details.cshtml#L84), le bouton « Louer » n'apparaît que si `IsAvailable` est vrai.

Test : louer Inception affiche « Film loué. » et le bouton disparaît ; relouer donne « Ce film est déjà loué. » ; un client inexistant donne « Client introuvable. ».

## 5. MongoDB : avis des clients

[ReviewService](ASPCoreFirstApp/Services/ReviewService.cs) :
- récupère tous les avis d'un film (`Find`) ;
- insère un avis (`InsertOneAsync`) ;
- calcule la moyenne des notes.

[Review](ASPCoreFirstApp/Models/Review.cs) a une structure variable : `Spoiler` et `Language` ne sont enregistrés que s'ils sont renseignés (`[BsonIgnoreIfNull]`), et les étiquettes sont une liste dans le document.

`MovieController.Details` charge le film depuis SQL Server, puis ses avis et sa note moyenne depuis MongoDB, et envoie le tout à la vue dans un [MovieDetailsViewModel](ASPCoreFirstApp/ViewModels/MovieDetailsViewModel.cs). Le formulaire « Donner un avis » est en bas de la page ([Details.cshtml:126](ASPCoreFirstApp/Views/Movie/Details.cshtml#L126)) et appelle l'action `AddReview`.

Ce qui change avec MongoDB :
- **schéma** : libre, deux avis n'ont pas forcément les mêmes champs ;
- **relations** : pas de clé étrangère ni de `JOIN` vers `Movie`, seulement un `MovieId` ;
- **transactions** : aucune transaction entre MongoDB et SQL Server ;
- **migrations** : aucune, la collection est créée au premier insert ;
- **outillage** : `MongoClient` et `IMongoCollection` au lieu d'un `DbContext`, sans `dotnet ef`.

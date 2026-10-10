# TP1

Création du projet (.NET 10) :

```bash
dotnet new mvc -n ASPCoreFirstApp
```

Lancement :

```bash
cd ASPCoreFirstApp
dotnet run
```

Puis ouvrir `http://localhost:5144/Movie`.

## 1. Systèmes de routage

### Question 1

Action `ByRelease` ([MovieController.cs:45-54](ASPCoreFirstApp/Controllers/MovieController.cs#L45-L54)), routée de deux façons :
- conventionnelle : route `released` dans [Program.cs:24-28](ASPCoreFirstApp/Program.cs#L24-L28), placée avant `default`, avec `defaults` car l'URL ne contient ni `{controller}` ni `{action}` ;
- par attribut : `[Route]` sur l'action ([MovieController.cs:46](ASPCoreFirstApp/Controllers/MovieController.cs#L46)).

J'ai testé les deux séparément, une seule active à la fois, pour savoir laquelle répondait (la route conventionnelle est maintenant en commentaire). Test : `/Movie/released/2020/03`.

### Question 2

`/Movie/released/2020` donnait une 404 : la route attendait 4 segments obligatoires et l'URL n'en a que 3. Pour rendre le mois optionnel, il faut `{month?}` dans la route et `int? month` dans l'action. Avec `int`, le mois absent vaut `0` ; avec `int?`, il vaut `null` et j'affiche seulement l'année ([MovieController.cs:49-52](ASPCoreFirstApp/Controllers/MovieController.cs#L49-L52)).

### Question 3

Contraintes `{year:int:length(4)}` et `{month:int:range(1,12)?}` ([MovieController.cs:46](ASPCoreFirstApp/Controllers/MovieController.cs#L46)) : `int` impose un entier, `length(4)` impose 4 caractères, `range(1,12)` impose une valeur entre 1 et 12. Si une contrainte n'est pas respectée (`/2020/13`, `/20/03`, `/abcd/03`), la route ne correspond pas, l'action n'est pas appelée, et on obtient une 404.

### Question 4

Toutes les actions de `MovieController` ont un `[Route]` ([Index](ASPCoreFirstApp/Controllers/MovieController.cs#L17-L18), [Edit](ASPCoreFirstApp/Controllers/MovieController.cs#L39), [ByRelease](ASPCoreFirstApp/Controllers/MovieController.cs#L46)). `Index` a deux routes, sinon `/Movie` ne marche plus.

Test de `MapControllers()` dans [Program.cs](ASPCoreFirstApp/Program.cs#L30-L35) :

| Configuration | `/Movie/Edit/5` (avec `[Route]`) | `/` (sans `[Route]`) |
|---|---|---|
| Aucune | 404 | 404 |
| `MapControllers()` seul | OK | 404 |
| `MapControllerRoute()` seul | OK | OK |

`MapControllers()` active seulement les routes par attributs. `MapControllerRoute()` crée la route conventionnelle et active aussi les attributs. Ici, `MapControllers()` n'est donc pas nécessaire.

Attributs ou conventionnel :
- lisibilité : avec les attributs, l'URL est au-dessus de l'action ; en conventionnel, il faut aller voir `Program.cs` ;
- granularité : une URL précise par action est plus simple avec un attribut ;
- répétition et maintenance : le conventionnel est une seule règle, modifiable à un seul endroit ; avec les attributs, on répète `Movie/` sur chaque action ;
- usage : attributs pour une API, conventionnel pour un site avec des vues.

## 2. Contrôleurs, modèles et ViewModel

### Question 5

[Customer](ASPCoreFirstApp/Models/Customer.cs), [MovieCustomerViewModel](ASPCoreFirstApp/ViewModels/MovieCustomerViewModel.cs), [MovieCustomerController](ASPCoreFirstApp/Controllers/MovieCustomerController.cs#L17-L33) et [la vue](ASPCoreFirstApp/Views/MovieCustomer/Index.cshtml). Test : `/MovieCustomer`.

Une vue n'accepte qu'un seul `@model`, et `return View(...)` n'envoie qu'un seul objet. On ne peut donc pas passer `Movie` et `List<Customer>` séparément. Le ViewModel les regroupe dans un seul objet, fait pour cette vue, sans modifier `Movie` ni `Customer`.

## 3. Récupération d'un client par son Id

### Question 6

La liste des clients est un champ `static` du contrôleur, partagé par les actions ([MovieCustomerController.cs:9-14](ASPCoreFirstApp/Controllers/MovieCustomerController.cs#L9-L14)). `CustomerDetails` cherche avec `FirstOrDefault`, qui renvoie `null` si aucun client ne correspond ([MovieCustomerController.cs:36-47](ASPCoreFirstApp/Controllers/MovieCustomerController.cs#L36-L47)). Test : `/MovieCustomer/CustomerDetails/2`, et `/99` pour « Client introuvable ».

### Question 7

- Action `Details`, avec `NotFound()` si le film n'existe pas, ce qui renvoie une vraie erreur HTTP 404 et pas un simple message : [MovieController.cs:25-37](ASPCoreFirstApp/Controllers/MovieController.cs#L25-L37).
- Liste : [Index.cshtml](ASPCoreFirstApp/Views/Movie/Index.cshtml#L51-L72), un tableau centré avec une ligne sur deux en gris. Chaque nom est un lien `asp-action="Details"` ([ligne 66](ASPCoreFirstApp/Views/Movie/Index.cshtml#L66)) dont ASP.NET génère l'URL.
- Détails : [Details.cshtml](ASPCoreFirstApp/Views/Movie/Details.cshtml#L47), deux blocs côte à côte avec `display: flex`.

Test : `/Movie`, puis cliquer sur un film.

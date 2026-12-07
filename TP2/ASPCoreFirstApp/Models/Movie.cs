namespace ASPCoreFirstApp.Models
{
    public class Movie
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public int GenreId { get; set; }   // la clé étrangère : la colonne dans la base
        public Genre? Genre { get; set; }  // l'objet Genre, pour faire movie.Genre.Name
        public bool IsAvailable { get; set; } = true;

    }
}
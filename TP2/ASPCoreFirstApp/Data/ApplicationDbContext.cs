using ASPCoreFirstApp.Models;          // pour Movie et Genre
using Microsoft.EntityFrameworkCore;   // pour DbContext et DbSet

namespace ASPCoreFirstApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        // Le constructeur reçoit les options (quel serveur, quelle base) et les transmet à EF Core
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Chaque DbSet devient une table de la base
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Genre> Genres { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Genre>().HasData(
                new Genre { Id = 1, Name = "Action" },
                new Genre { Id = 2, Name = "Drame" },
                new Genre { Id = 3, Name = "Comédie" });
        }
    }
}
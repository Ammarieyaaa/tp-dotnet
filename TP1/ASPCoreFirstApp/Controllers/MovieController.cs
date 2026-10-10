using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private static List<Movie> movies = new List<Movie>
        {
            new Movie { Id = 1, Name = "Inception" },
            new Movie { Id = 2, Name = "The Matrix" },
            new Movie { Id = 3, Name = "Interstellar" },
            new Movie { Id = 4, Name = "Blade Runner 2049" }
        };

        // GET /Movie : la liste des films
        [Route("Movie")]
        [Route("Movie/Index")]
        public IActionResult Index()
        {
            return View(movies);
        }

        // GET /Movie/Details/3 : les détails d'un film
        [Route("Movie/Details/{id:int}")]
        public IActionResult Details(int id)
        {
            // chercher le film dont l'Id correspond, ou null s'il n'existe pas
            Movie? movie = movies.FirstOrDefault(m => m.Id == id);

            if (movie == null)
            {
                return NotFound(); 
            }

            return View(movie); // → Views/Movie/Details.cshtml
        }

        [Route("Movie/Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            return Content("Test Id " + id);
        }

        //Attribute Routing
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int? month, int year)
        {
            if (month == null)
            {
                return Content("Year: " + year);
            }
            return Content("Year: " + year + " Month: " + month);
        }
    }
}
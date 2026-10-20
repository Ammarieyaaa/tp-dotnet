using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _db;

        public MovieController(ApplicationDbContext db)
        {
            _db = db;
        }

        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            if (pageSize < 1 || pageSize > 50)
            {
                pageSize = 5;
            }

            IQueryable<Movie> query = _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking();

            query = sortOrder switch
            {
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name" => query.OrderBy(m => m.Name),
                "name_desc" => query.OrderByDescending(m => m.Name),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
                _ => query.OrderBy(m => m.Id)
            };

            int totalMovies = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalMovies / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var movies = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = string.IsNullOrEmpty(sortOrder) ? "id_desc" : "";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = totalPages;

            return View(movies);
        }

        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            Movie? movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        public IActionResult Create()
        {
            ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
                return View(movie);
            }

            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            Movie? movie = await _db.Movies.FindAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            if (id != movie.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
                return View(movie);
            }

            _db.Movies.Update(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            Movie? movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Movie? movie = await _db.Movies.FindAsync(id);

            if (movie != null)
            {
                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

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
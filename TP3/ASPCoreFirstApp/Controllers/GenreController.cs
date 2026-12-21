namespace ASPCoreFirstApp.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;   // ToListAsync, FirstOrDefaultAsync, AsNoTracking
using ASPCoreFirstApp.Data;            // ApplicationDbContext
using ASPCoreFirstApp.Models;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        return View(
            await _db.Genres
                    .AsNoTracking()
                    .ToListAsync()
        );
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        _db.Genres.Add(genre);

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}

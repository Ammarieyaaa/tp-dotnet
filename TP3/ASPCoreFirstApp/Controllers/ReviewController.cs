using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers
{
    public class ReviewController : Controller
    {
        private readonly ReviewService _reviews;

        public ReviewController(ReviewService reviews)
        {
            _reviews = reviews;
        }

        public async Task<IActionResult> Index(int id)
        {
            var reviews = await _reviews.GetByMovieAsync(id);
            var average = await _reviews.GetAverageRatingAsync(id);
            return Json(new { movieId = id, average, reviews });
        }

        public async Task<IActionResult> Demo(int id)
        {
            await _reviews.AddAsync(new Review
            {
                MovieId = id,
                Rating = 4,
                Comment = "Avis de test",
                Tags = new List<string> { "test", "mongodb" }
            });
            return RedirectToAction(nameof(Index), new { id });
        }
    }
}
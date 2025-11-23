// Controllers/ReviewController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;


namespace WebApplication2.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReviewController(AppDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // AJOUTER UN AVIS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int rating, string comment)
        {
            var user = await _userManager.GetUserAsync(User);

            // Vérifie si déjà un avis
            var existing = await _context.Reviews
                .AnyAsync(r => r.ProductId == productId && r.UserId == user.Id);

            if (existing)
            {
                TempData["ReviewError"] = "Vous avez déjà laissé un avis.";
                return RedirectToAction("Details", "Product", new { id = productId });
            }

            var review = new Review
            {
                ProductId = productId,
                UserId = user.Id,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.Now,
                IsApproved = false // ← Caché jusqu'à approbation
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["ReviewSuccess"] = "Avis envoyé ! En attente de modération.";
            return RedirectToAction("Details", "Product", new { id = productId });
        }

        // ADMIN : APPROUVER
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                review.IsApproved = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("PendingReviews", "Admin");
        }
    }
}
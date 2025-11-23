using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Models;

namespace WebApplication2.Controllers
{
    [Authorize] // Optionnel : protège le dashboard
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public HomeController(AppDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // Compter les produits
            ViewBag.ProductCount = await _context.Products.CountAsync();

            // Compter les catégories
            ViewBag.CategoryCount = await _context.Categories.CountAsync();

            // Compter les utilisateurs
            ViewBag.UserCount = await _userManager.Users.CountAsync();
            // Dans HomeController
            ViewBag.OrderCount = await _context.Orders.CountAsync();

            return View();
        }
    }
}
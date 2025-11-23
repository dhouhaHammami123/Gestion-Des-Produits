// Controllers/ProductController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
          // ← ICI : AppDbContext
using WebApplication2.Models;
using WebApplication2.Models.Repositories;
using WebApplication2.ViewModels;
using System.IO;
using System.Linq;

namespace WebApplication2.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly AppDbContext _context; // ← OK maintenant

        public ProductController(
            IProductRepository productRepository,
            ICategoryRepository categoryRepository,
            IWebHostEnvironment hostingEnvironment,
            AppDbContext context)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _hostingEnvironment = hostingEnvironment;
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult Index(int? categoryId, int page = 1)
        {
            ViewData["Categories"] = _categoryRepository.GetAll();

            int pageSize = 4;
            IQueryable<Product> query = _productRepository.GetAllProducts();

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            var total = query.Count();
            var products = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.TotalPages = (int)System.Math.Ceiling(total / (double)pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.CategoryId = categoryId;

            return View(products);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            ViewData["Categories"] = _categoryRepository.GetAll();

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Reviews.Where(r => r.IsApproved))
                    .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            ViewBag.AverageRating = product.Reviews.Any()
                ? product.Reviews.Average(r => r.Rating)
                : 0.0;
            ViewBag.ReviewCount = product.Reviews.Count;

            return View(product);
        }

        public IActionResult Create()
        {
            ViewData["Categories"] = _categoryRepository.GetAll();
            ViewBag.CategoryId = new SelectList(_categoryRepository.GetAll(), "CategoryId", "CategoryName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateViewModel model)
        {
            ViewBag.CategoryId = new SelectList(_categoryRepository.GetAll(), "CategoryId", "CategoryName");

            if (ModelState.IsValid)
            {
                string fileName = null;
                if (model.ImagePath != null)
                {
                    fileName = UploadImage(model.ImagePath);
                }

                var product = new Product
                {
                    Name = model.Name,
                    Price = model.Price,
                    QteStock = model.QteStock,
                    CategoryId = model.CategoryId,
                    Image = fileName,
                    Description = model.Description ?? ""
                };

                _productRepository.Add(product);
                return RedirectToAction("Details", new { id = product.ProductId });
            }
            return View(model);
        }

        public IActionResult Edit(int id)
        {
            ViewData["Categories"] = _categoryRepository.GetAll();
            ViewBag.CategoryId = new SelectList(_categoryRepository.GetAll(), "CategoryId", "CategoryName");

            var product = _productRepository.GetById(id);
            if (product == null) return NotFound();

            var model = new EditViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Price = product.Price,
                QteStock = product.QteStock,
                CategoryId = product.CategoryId,
                ExistingImagePath = product.Image,
                Description = product.Description
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(EditViewModel model)
        {
            ViewBag.CategoryId = new SelectList(_categoryRepository.GetAll(), "CategoryId", "CategoryName");

            if (ModelState.IsValid)
            {
                var product = _productRepository.GetById(model.ProductId);
                if (product == null) return NotFound();

                product.Name = model.Name;
                product.Price = model.Price;
                product.QteStock = model.QteStock;
                product.CategoryId = model.CategoryId;
                product.Description = model.Description ?? "";

                if (model.ImagePath != null)
                {
                    if (!string.IsNullOrEmpty(model.ExistingImagePath))
                    {
                        var oldPath = Path.Combine(_hostingEnvironment.WebRootPath, "images", model.ExistingImagePath);
                        if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                    }
                    product.Image = UploadImage(model.ImagePath);
                }

                _productRepository.Update(product);
                return RedirectToAction("Index");
            }
            return View(model);
        }

        private string UploadImage(IFormFile file)
        {
            var folder = Path.Combine(_hostingEnvironment.WebRootPath, "images");
            var fileName = Guid.NewGuid() + "_" + file.FileName;
            var filePath = Path.Combine(folder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            file.CopyTo(stream);

            return fileName;
        }

        public IActionResult Delete(int id)
        {
            var product = _productRepository.GetById(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            _productRepository.Delete(id);
            return RedirectToAction("Index");
        }

        public IActionResult Search(string val)
        {
            ViewData["Categories"] = _categoryRepository.GetAll();
            var result = _productRepository.FindByName(val);
            return View("Index", result);
        }
    }
}
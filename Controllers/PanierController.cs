using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WebApplication2.Models;
using WebApplication2.Models.Help;
using WebApplication2.Models.Repositories;
using WebApplication2.ViewModels;

namespace WebApplication2.Controllers
{
    public class PanierController : Controller
    {
        private readonly IProductRepository productRepository;
        private readonly IOrderRepository orderRepository;
        private readonly UserManager<IdentityUser> userManager;

        public PanierController(
            IProductRepository productRepository,
            IOrderRepository orderRepository,
            UserManager<IdentityUser> userManager)
        {
            this.productRepository = productRepository;
            this.orderRepository = orderRepository;
            this.userManager = userManager;
        }

        // Méthode privée pour mettre à jour le compteur dans la Session
        private void UpdateCartCount()
        {
            var count = ListeCart.Instance.Items.Sum(item => item.quantite);
            HttpContext.Session.SetInt32("CartCount", count);
        }

        public ActionResult Index()
        {
            ViewBag.Liste = ListeCart.Instance.Items;
            ViewBag.total = ListeCart.Instance.GetSubTotal();
            UpdateCartCount(); // Mise à jour du badge
            return View();
        }

        public ActionResult AddProduct(int id)
        {
            Product pp = productRepository.GetById(id);
            if (pp != null)
            {
                ListeCart.Instance.AddItem(pp);
                UpdateCartCount(); // Badge mis à jour
            }
            ViewBag.Liste = ListeCart.Instance.Items;
            ViewBag.total = ListeCart.Instance.GetSubTotal();
            return View("Index");
        }

        [HttpPost]
        public ActionResult PlusProduct(int id)
        {
            Product pp = productRepository.GetById(id);
            if (pp != null)
            {
                ListeCart.Instance.AddItem(pp);
                UpdateCartCount(); // Badge mis à jour
            }

            var trouve = ListeCart.Instance.Items.FirstOrDefault(a => a.Prod.ProductId == id);
            if (trouve != null)
            {
                var results = new
                {
                    ct = 1,
                    Total = ListeCart.Instance.GetSubTotal(),
                    Quatite = trouve.quantite,
                    TotalRow = trouve.TotalPrice
                };
                return Json(results);
            }
            return Json(new { ct = 0 });
        }

        [HttpPost]
        public ActionResult MinusProduct(int id)
        {
            Product pp = productRepository.GetById(id);
            if (pp != null)
            {
                ListeCart.Instance.SetLessOneItem(pp);
                UpdateCartCount(); // Badge mis à jour
            }

            var trouve = ListeCart.Instance.Items.FirstOrDefault(a => a.Prod.ProductId == id);
            if (trouve != null)
            {
                var results = new
                {
                    Total = ListeCart.Instance.GetSubTotal(),
                    Quatite = trouve.quantite,
                    TotalRow = trouve.TotalPrice,
                    ct = 1
                };
                return Json(results);
            }
            else
            {
                UpdateCartCount(); // Même si supprimé, on met à jour
                return Json(new { ct = 0 });
            }
        }

        [HttpPost]
        public ActionResult RemoveProduct(int id)
        {
            Product pp = productRepository.GetById(id);
            if (pp != null)
            {
                ListeCart.Instance.RemoveItem(pp);
                UpdateCartCount(); // Badge mis à jour
            }

            return Json(new
            {
                Total = ListeCart.Instance.GetSubTotal(),
            });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login", "Account", new { returnUrl = "/Panier/Checkout" });

            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var cartItems = ListeCart.Instance.Items.ToList();
            var totalAmount = ListeCart.Instance.GetSubTotal();

            var viewModel = new OrderViewModel
            {
                CartItems = cartItems.Select(item => new CartItemViewModel
                {
                    ProductName = item.Prod.Name,
                    Quantity = item.quantite,
                    Price = item.Prod.Price
                }).ToList(),
                TotalAmount = totalAmount
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public IActionResult Checkout(OrderViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = userManager.GetUserAsync(User).Result;
                if (user == null)
                {
                    TempData["ErrorMessage"] = "Utilisateur non trouvé.";
                    return RedirectToAction("Login", "Account");
                }

                var cartItems = ListeCart.Instance.Items.ToList();
                if (!cartItems.Any())
                {
                    TempData["ErrorMessage"] = "Votre panier est vide.";
                    return RedirectToAction("Index");
                }

                var order = new Order
                {
                    CustomerName = user.UserName,
                    Email = user.Email,
                    Address = model.Address,
                    TotalAmount = ListeCart.Instance.GetSubTotal(),
                    OrderDate = DateTime.Now,
                    UserId = user.Id,
                    Items = cartItems.Select(item => new OrderItem
                    {
                        ProductName = item.Prod.Name,
                        Quantity = item.quantite,
                        Price = item.Prod.Price
                    }).ToList()
                };

                orderRepository.Add(order);
                ListeCart.Instance.Items.Clear();
                UpdateCartCount(); // Réinitialise le badge à 0
                HttpContext.Session.Remove("CartCount"); // Optionnel : nettoyer

                TempData["SuccessMessage"] = "Commande passée avec succès !";
                return RedirectToAction("Confirmation", new { orderId = order.Id });
            }

            TempData["ErrorMessage"] = "Veuillez remplir tous les champs.";
            return View(model);
        }

        public IActionResult Confirmation(int orderId)
        {
            var order = orderRepository.GetById(orderId);
            if (order == null) return NotFound();
            return View(order);
        }

        public IActionResult Payer(int orderId)
        {
            var order = orderRepository.GetById(orderId);
            if (order == null) return NotFound();

            return View(order);
        }

        [HttpPost]
        public IActionResult ConfirmerPaiement(int orderId)
        {
            var order = orderRepository.GetById(orderId);
            if (order == null) return NotFound();

            ListeCart.Instance.Items.Clear();
            HttpContext.Session.Remove("CartCount");

            TempData["Success"] = "Paiement accepté avec succès !";
            TempData["OrderId"] = order.Id;

            return RedirectToAction("Merci");
        }

        public IActionResult Merci()
        {
            ViewBag.OrderId = TempData["OrderId"];
            return View();
        }

        // ==================== ACTION FINALE FIXÉE ====================
        public IActionResult DownloadInvoice(int id)
        {
            var order = orderRepository.GetById(id);
            if (order == null) return NotFound();

            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);

            // Polices intégrées
            var regular = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
            var bold = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);

            // Titre principal
            document.Add(new Paragraph("FACTURE")
                .SetFont(bold)
                .SetFontSize(28)
                .SetTextAlignment(TextAlignment.CENTER));

            document.Add(new Paragraph($"Commande n° {order.Id}")
                .SetFont(bold)
                .SetFontSize(18)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginTop(10));

            // Date formatée en français
            var dateStr = order.OrderDate.ToString("dd MMMM yyyy 'à' HH:mm", new CultureInfo("fr-FR"));
            document.Add(new Paragraph($"Date : {dateStr}")
                .SetFont(regular)
                .SetMarginTop(20));

            // Infos client
            document.Add(new Paragraph($"Client : {order.CustomerName}").SetFont(regular));
            document.Add(new Paragraph($"Email : {order.Email}").SetFont(regular));
            document.Add(new Paragraph($"Adresse : {order.Address}").SetFont(regular));

            // Tableau des produits
            float[] columnWidths = { 50, 15, 10, 25 };
            iText.Layout.Element.Table table = new iText.Layout.Element.Table(UnitValue.CreatePercentArray(columnWidths));
            table.SetWidth(UnitValue.CreatePercentValue(100));
            table.SetMarginTop(30);

            // En-têtes
            table.AddHeaderCell(new Cell().Add(new Paragraph("Produit").SetFont(bold).SetFontSize(12)));
            table.AddHeaderCell(new Cell().Add(new Paragraph("Prix unitaire").SetFont(bold).SetFontSize(12)));
            table.AddHeaderCell(new Cell().Add(new Paragraph("Qté").SetFont(bold).SetFontSize(12)));
            table.AddHeaderCell(new Cell().Add(new Paragraph("Total").SetFont(bold).SetFontSize(12)));

            // Lignes produits
            foreach (var item in order.Items)
            {
                table.AddCell(new Cell().Add(new Paragraph(item.ProductName).SetFont(regular)));
                table.AddCell(new Cell().Add(new Paragraph($"{item.Price:F2} TND").SetFont(regular)));
                table.AddCell(new Cell().Add(new Paragraph(item.Quantity.ToString()).SetFont(regular)));
                table.AddCell(new Cell().Add(new Paragraph($"{item.Price * item.Quantity:F2} TND").SetFont(regular)));
            }

            // Ligne TOTAL
            table.AddCell(new Cell(1, 3)
                .Add(new Paragraph("TOTAL").SetFont(bold).SetFontSize(16))
                .SetTextAlignment(TextAlignment.RIGHT)
                .SetBackgroundColor(ColorConstants.LIGHT_GRAY)
                .SetPadding(10));

            table.AddCell(new Cell(1, 1)
                .Add(new Paragraph($"{order.TotalAmount:F2} TND").SetFont(bold).SetFontSize(16))
                .SetBackgroundColor(ColorConstants.LIGHT_GRAY)
                .SetPadding(10));

            document.Add(table);

            // Pied de page
            document.Add(new Paragraph("Merci pour votre confiance !")
                .SetFont(regular)
                .SetFontSize(14)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginTop(60));

            document.Add(new Paragraph("Votre boutique préférée ♥")
                .SetFont(regular)
                .SetFontSize(10)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginTop(10));

            document.Close();

            return File(stream.ToArray(), "application/pdf", $"Facture_Commande_{order.Id}.pdf");
        }
    }
}

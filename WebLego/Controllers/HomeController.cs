using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WebLego.DataSet.GdrService;
using WebLego.Models;
using WebLego.Models.ViewModel;

namespace WebLego.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly DbpouletLgv4Context _context;

        public HomeController(ILogger<HomeController> logger, DbpouletLgv4Context context)
        {
            _logger = logger;
            _context = context;
        }

        // ==== MVC: INDEX (giữ nguyên hoàn toàn) ====
        public IActionResult Index()
        {
            var now = DateTime.Now;

            var viewModel = new HomeViewModel
            {
                FeaturedProducts = _context.Products
                    .Include(p => p.ProductImages)
                    .Where(p => p.IsFeatured == true)
                    .ToList(),
                PromotionProducts = _context.Products
                    .Include(p => p.ProductImages)
                    .Where(p => p.DiscountPrice.HasValue
                                && p.PromotionStartDate <= now
                                && p.PromotionEndDate >= now)
                    .ToList()
            };

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                ViewBag.FavoriteProductIds = _context.Favorites
                    .Where(f => f.UserId == userId.Value)
                    .Select(f => f.ProductId)
                    .ToList();
            }
            else
            {
                ViewBag.FavoriteProductIds = new List<int>();
            }

            return View(viewModel);
        }

        // ==== API: Lấy featured products ====
        [HttpGet("/Home/api/featured")]
        [Produces("application/json")]
        public async Task<IActionResult> GetFeaturedApi()
        {
            var now = DateTime.Now;
            var products = await _context.Products
                .Include(p => p.ProductImages)
                .Where(p => p.IsFeatured == true)
                .Select(p => new {
                    productId = p.ProductId,
                    productName = p.ProductName,
                    ageRange = p.AgeRange,
                    pieceCount = p.PieceCount,
                    rating = p.Rating,
                    imageUrl = p.ProductImages.FirstOrDefault(i => i.IsMain == true).ImageUrl,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    promotionStart = p.PromotionStartDate,
                    promotionEnd = p.PromotionEndDate
                })
                .ToListAsync();
            return Ok(new { success = true, products });
        }

        // ==== API: Lấy promotion products ====
        [HttpGet("/Home/api/promotion")]
        [Produces("application/json")]
        public async Task<IActionResult> GetPromotionApi()
        {
            var now = DateTime.Now;
            var products = await _context.Products
                .Include(p => p.ProductImages)
                .Where(p => p.DiscountPrice.HasValue
                            && p.PromotionStartDate <= now
                            && p.PromotionEndDate >= now)
                .Select(p => new {
                    productId = p.ProductId,
                    productName = p.ProductName,
                    rating = p.Rating,
                    imageUrl = p.ProductImages.FirstOrDefault(i => i.IsMain == true).ImageUrl,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    promotionStart = p.PromotionStartDate,
                    promotionEnd = p.PromotionEndDate
                })
                .ToListAsync();
            return Ok(new { success = true, products });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WebLego.Controllers
{
    public class ProductController : Controller
    {
        private readonly DbpouletLgv4Context _context;
        private const int PageSize = 9;

        public ProductController(DbpouletLgv4Context context)
        {
            _context = context;
        }

        [HttpGet("/Product/Index/{id?}")]
        public IActionResult Index(int? id, decimal? minPrice, decimal? maxPrice, bool? isPromotion, string search)
        {
            Console.WriteLine($"[DEBUG] Category ID: {id}");

            ViewBag.CurrentCategoryId = id;
            ViewBag.IsPromotion = isPromotion ?? false;
            ViewBag.SearchTerm = search;

            var query = _context.Products.Include(p => p.ProductImages).AsQueryable();

            if (id.HasValue)
                query = query.Where(p => p.CategoryId == id.Value);

            if (ViewBag.IsPromotion)
            {
                var now = DateTime.Now;
                query = query.Where(p => p.DiscountPrice != null &&
                                         p.PromotionStartDate <= now &&
                                         p.PromotionEndDate >= now);
            }

            if (minPrice.HasValue)
                query = query.Where(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice.Value);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search));

            var products = query.ToList();

            var model = new WebLego.Models.ViewModel.ProductListViewModel
            {
                CategoryName = id.HasValue ? (_context.Categories.FirstOrDefault(c => c.CategoryId == id)?.CategoryName ?? "Tất cả sản phẩm") : "Tất cả sản phẩm",
                Products = products
            };

            return View(model);
        }

        [HttpGet("/Product/Detail/{id}")]
        public IActionResult Detail(int id)
        {
            var product = _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.Category)
                .FirstOrDefault(p => p.ProductId == id);

            if (product == null)
                return NotFound();

            // Có thể truyền sang ViewModel nếu muốn
            return View(product);
        }



        // API: Lấy danh sách sản phẩm (filter, paging, search, promotion)
        [HttpGet("/Product/api/list")]
        [Produces("application/json")]
        public IActionResult GetProductsApi(
            int? id,
            int page = 1,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool isPromotion = false,
            string search = null)
        {
            var query = _context.Products
                .Include(p => p.ProductImages)
                .AsQueryable();

            // Tìm kiếm theo tên
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.ProductName.Contains(search));
            }

            // Lấy trạng thái isPromotion từ Query
            bool isPromotionApplied = Request.Query.ContainsKey("isPromotion")
                && bool.TryParse(Request.Query["isPromotion"], out bool promo)
                && promo;

            // Áp dụng lọc danh mục
            string currentCategory = null;
            int? currentCategoryId = null;
            if (id.HasValue)
            {
                query = query.Where(p => p.CategoryId == id.Value);
                var category = _context.Categories
                    .Where(c => c.CategoryId == id.Value)
                    .Select(c => new { c.CategoryId, c.CategoryName })
                    .FirstOrDefault();
                currentCategory = category?.CategoryName;
                currentCategoryId = category?.CategoryId;
            }

            // Áp dụng lọc khuyến mãi
            DateTime? promoEndDate = null;
            if (isPromotionApplied)
            {
                var now = DateTime.Now;
                query = query.Where(p => p.DiscountPrice != null &&
                                         p.PromotionStartDate <= now &&
                                         p.PromotionEndDate >= now);

                promoEndDate = query.Any() ? query.Select(p => p.PromotionEndDate).Min() : (DateTime?)null;
            }

            // Áp dụng lọc giá
            if (minPrice.HasValue || maxPrice.HasValue)
            {
                query = query.Where(p =>
                    (!isPromotionApplied || !p.DiscountPrice.HasValue
                        ? p.Price >= (minPrice ?? decimal.MinValue) && p.Price <= (maxPrice ?? decimal.MaxValue)
                        : p.DiscountPrice >= (minPrice ?? decimal.MinValue) && p.DiscountPrice <= (maxPrice ?? decimal.MaxValue))
                );
            }

            int totalItems = query.Count();

            var products = query
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(p => new
                {
                    productId = p.ProductId,
                    productName = p.ProductName,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    promotionStartDate = p.PromotionStartDate,
                    promotionEndDate = p.PromotionEndDate,
                    categoryId = p.CategoryId,
                    images = p.ProductImages.Select(pi => new { pi.ImageUrl, pi.IsMain }).ToList()
                })
                .ToList();

            // Lấy danh sách sản phẩm yêu thích của user (nếu đã đăng nhập)
            var userId = HttpContext.Session.GetInt32("UserId");
            List<int> favoriteProductIds = new List<int>();
            if (userId.HasValue)
            {
                favoriteProductIds = _context.Favorites
                    .Where(f => f.UserId == userId.Value)
                    .Select(f => f.ProductId)
                    .ToList();
            }

            return Ok(new
            {
                success = true,
                products,
                currentPage = page,
                totalPages = (int)Math.Ceiling((double)totalItems / PageSize),
                isPromotion = isPromotionApplied,
                promoEndDate,
                currentCategory,
                currentCategoryId,
                favoriteProductIds,
                totalItems
            });
        }

        // API: Lấy chi tiết sản phẩm
        [HttpGet("/Product/api/detail/{id}")]
        [Produces("application/json")]
        public IActionResult GetProductDetailApi(int id)
        {
            var product = _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.Category)
                .FirstOrDefault(p => p.ProductId == id);

            if (product == null)
            {
                return NotFound(new { success = false, message = "Sản phẩm không tồn tại!" });
            }

            return Ok(new
            {
                success = true,
                product = new
                {
                    productId = product.ProductId,
                    productName = product.ProductName,
                    price = product.Price,
                    discountPrice = product.DiscountPrice,
                    promotionStartDate = product.PromotionStartDate,
                    promotionEndDate = product.PromotionEndDate,
                    description = product.ProductDes,
                    categoryId = product.CategoryId,
                    categoryName = product.Category?.CategoryName,
                    images = product.ProductImages.Select(pi => new { pi.ImageUrl, pi.IsMain }).ToList()
                }
            });
        }
    }
}

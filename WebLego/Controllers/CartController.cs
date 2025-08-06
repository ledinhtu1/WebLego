using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using WebLego.Models.ViewModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace WebLego.Controllers
{
    public class CartController : Controller
    {
        private readonly DbpouletLgv4Context _context;

        public CartController(DbpouletLgv4Context context)
        {
            _context = context;
        }

        // Đặt dưới các API, trong public class CartController
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var now = DateTime.Now;
            var carts = _context.Carts
                .Where(c => c.UserId == userId)
                .Include(c => c.Product)
                .ThenInclude(p => p.ProductImages)
                .ToList();

            var cartItems = carts.Select(c => new WebLego.Models.ViewModel.CartItemViewModel
            {
                ProductId = c.ProductId,
                ProductName = c.Product.ProductName,
                ImageUrl = c.Product.ProductImages.FirstOrDefault(i => i.IsMain == true)?.ImageUrl ?? "/images/placeholder.png",
                Price = (c.Product.DiscountPrice.HasValue && c.Product.PromotionStartDate <= now && c.Product.PromotionEndDate >= now) ? c.Product.DiscountPrice.Value : c.Product.Price,
                OriginalPrice = c.Product.Price,
                Quantity = c.Quantity,
                Total = ((c.Product.DiscountPrice.HasValue && c.Product.PromotionStartDate <= now && c.Product.PromotionEndDate >= now) ? c.Product.DiscountPrice.Value : c.Product.Price) * c.Quantity,
                IsDiscounted = (c.Product.DiscountPrice.HasValue && c.Product.PromotionStartDate <= now && c.Product.PromotionEndDate >= now),
                Savings = (c.Product.DiscountPrice.HasValue && c.Product.PromotionStartDate <= now && c.Product.PromotionEndDate >= now) ? (c.Product.Price - c.Product.DiscountPrice.Value) : 0
            }).ToList();

            // Danh sách gợi ý (ví dụ: sản phẩm nổi bật)
            var recommended = _context.Products
                .Include(p => p.ProductImages)
                .Where(p => (bool)p.IsFeatured)
                .Take(4)
                .ToList();

            // Sản phẩm yêu thích
            var favoriteProductIds = _context.Favorites.Where(f => f.UserId == userId).Select(f => f.ProductId).ToList();

            ViewBag.Recommended = recommended;
            ViewBag.FavoriteProductIds = favoriteProductIds;

            return View(cartItems);
        }


        // API: Thêm vào giỏ
        [HttpPost("/Cart/api/add")]
        [Produces("application/json")]
        public async Task<IActionResult> AddToCartApi([FromBody] int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return NotFound(new { success = false, message = "Sản phẩm không tồn tại." });

            var existing = await _context.Carts
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (existing != null)
                existing.Quantity++;
            else
                await _context.Carts.AddAsync(new Cart
                {
                    UserId = userId.Value,
                    ProductId = productId,
                    Quantity = 1,
                    AddedAt = DateTime.Now
                });

            await _context.SaveChangesAsync();

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new { success = true, cartCount = count });
        }

        // API: Tăng số lượng
        [HttpPost("/Cart/api/increase")]
        [Produces("application/json")]
        public async Task<IActionResult> IncreaseQuantityApi([FromBody] int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            var item = await _context.Carts
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (item == null)
                return NotFound(new { success = false, message = "Sản phẩm không trong giỏ." });

            item.Quantity++;
            await _context.SaveChangesAsync();

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new { success = true, cartCount = count, quantity = item.Quantity });
        }

        // API: Giảm số lượng
        [HttpPost("/Cart/api/decrease")]
        [Produces("application/json")]
        public async Task<IActionResult> DecreaseQuantityApi([FromBody] int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            var item = await _context.Carts
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (item == null)
                return NotFound(new { success = false, message = "Sản phẩm không trong giỏ." });

            item.Quantity--;
            if (item.Quantity <= 0)
                _context.Carts.Remove(item);

            await _context.SaveChangesAsync();

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new
            {
                success = true,
                cartCount = count,
                quantity = item.Quantity < 0 ? 0 : item.Quantity
            });
        }

        // API: Xoá sản phẩm
        [HttpPost("/Cart/api/remove")]
        [Produces("application/json")]
        public async Task<IActionResult> RemoveFromCartApi([FromBody] int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            var item = await _context.Carts
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (item != null)
                _context.Carts.Remove(item);

            await _context.SaveChangesAsync();

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new { success = true, cartCount = count });
        }

        // API: Xoá nhiều sản phẩm
        [HttpPost("/Cart/api/remove-selected")]
        [Produces("application/json")]
        public async Task<IActionResult> RemoveSelectedApi([FromBody] int[] selectedProductIds)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            foreach (var pid in selectedProductIds ?? Array.Empty<int>())
            {
                var item = await _context.Carts
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == pid);
                if (item != null)
                    _context.Carts.Remove(item);
            }

            await _context.SaveChangesAsync();

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new { success = true, cartCount = count });
        }

        // API: Lấy danh sách giỏ hàng
        [HttpGet("/Cart/api/items")]
        [Produces("application/json")]
        public async Task<IActionResult> GetCartItemsApi()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập." });

            var now = DateTime.Now;
            var carts = await _context.Carts
                .Where(c => c.UserId == userId)
                .Include(c => c.Product)
                    .ThenInclude(p => p.ProductImages)
                .ToListAsync();

            var items = carts.Select(c =>
            {
                var price = (c.Product.DiscountPrice.HasValue
                             && c.Product.PromotionStartDate <= now
                             && c.Product.PromotionEndDate >= now)
                    ? c.Product.DiscountPrice.Value
                    : c.Product.Price;

                var savings = (c.Product.DiscountPrice.HasValue
                             && c.Product.PromotionStartDate <= now
                             && c.Product.PromotionEndDate >= now)
                    ? (c.Product.Price - c.Product.DiscountPrice.Value)
                    : 0m;

                // dùng == true để kiểm tra nullable bool
                var img = c.Product.ProductImages.FirstOrDefault(i => i.IsMain == true)?.ImageUrl;
                var imageUrl = !string.IsNullOrEmpty(img)
                    ? img
                    : "/images/placeholder.png";

                return new
                {
                    c.ProductId,
                    c.Product.ProductName,
                    imageUrl,
                    price,
                    c.Quantity,
                    total = price * c.Quantity,
                    isDiscounted = savings > 0,
                    savings
                };
            });

            var totalAmount = items.Sum(x => x.total);
            return Ok(new { success = true, items, totalAmount });
        }

        // API: Số lượng icon giỏ
        [HttpGet("/Cart/api/icon")]
        [Produces("application/json")]
        public async Task<IActionResult> CartIconApi()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Ok(new { success = false, cartCount = 0 });

            var count = await _context.Carts
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return Ok(new { success = true, cartCount = count });
        }
    }
}

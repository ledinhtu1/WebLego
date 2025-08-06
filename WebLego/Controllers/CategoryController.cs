using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using WebLego.Models.ViewModel;

namespace WebLego.Controllers
{
    public class CategoryController : Controller
    {
        private readonly DbpouletLgv4Context _context;

        public CategoryController(DbpouletLgv4Context context)
        {
            _context = context;
        }

        // ==== MVC View ====
        [HttpGet("/Category/{id}")]
        public IActionResult Index(int id)
        {
            var category = _context.Categories.FirstOrDefault(c => c.CategoryId == id);
            if (category == null)
                return NotFound();

            var products = _context.Products
                .Where(p => p.CategoryId == id && p.ProductStatus == "Active")
                .Include(p => p.ProductImages)
                .ToList();

            var viewModel = new ProductListViewModel
            {
                CategoryName = category.CategoryName,
                Products = products
            };

            return View(viewModel);
        }

        // ==== API Endpoint ====
        [HttpGet("/Category/api/products/{id}")]
        [Produces("application/json")]
        public async Task<IActionResult> GetProductsApi(int id)
        {
            var items = await _context.Products
                .Where(p => p.CategoryId == id && p.ProductStatus == "Active")
                .Include(p => p.ProductImages)
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.Price,
                    p.DiscountPrice,
                    // lấy ảnh đầu tiên nếu có, không quan tâm IsMain
                    imageUrl = p.ProductImages
                                 .Select(pi => pi.ImageUrl)
                                 .FirstOrDefault()
                               ?? "/images/products/default.png"
                })
                .ToListAsync();

            return Ok(new { success = true, products = items });
        }
    }
}

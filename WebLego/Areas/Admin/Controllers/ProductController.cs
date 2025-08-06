using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebLego.Areas.Admin.Models;
using WebLego.DataSet.GdrService;

namespace WebLego.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class ProductController : Controller
    {
        private readonly DbpouletLgv4Context _db;
        private readonly IWebHostEnvironment _env;
        private const int PageSize = 10;

        public ProductController(DbpouletLgv4Context db,
                                 IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // GET: /Admin/Product
        public async Task<IActionResult> Index(
            string SearchName,
            int? SelectedCategoryId,
            string SelectedStatus,
            int page = 1)
        {
            var q = _db.Products
                       .Include(p => p.Category)
                       .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchName))
                q = q.Where(p => p.ProductName.Contains(SearchName));

            if (SelectedCategoryId.HasValue)
                q = q.Where(p => p.CategoryId == SelectedCategoryId.Value);

            if (!string.IsNullOrWhiteSpace(SelectedStatus))
                q = q.Where(p => p.ProductStatus == SelectedStatus);

            var total = await q.CountAsync();
            var items = await q
                           .OrderBy(p => p.ProductId)
                           .Skip((page - 1) * PageSize)
                           .Take(PageSize)
                           .ToListAsync();

            var cats = await _db.Categories
                                .OrderBy(c => c.CategoryName)
                                .ToListAsync();

            var vm = new ProductIndexViewModel
            {
                Products = items,
                Categories = new SelectList(cats, "CategoryId", "CategoryName"),
                Statuses = new[]
                {
                    new SelectListItem("Hoạt động","Hoạt động"),
                    new SelectListItem("Ngừng hoạt động","Ngừng hoạt động")
                },
                SearchName = SearchName,
                SelectedCategoryId = SelectedCategoryId,
                SelectedStatus = SelectedStatus,
                Page = page,
                PageSize = PageSize,
                TotalItems = total
            };

            return View(vm);
        }

        // POST: /Admin/Product/DeleteSelected
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSelected(int[] selectedIds)
        {
            foreach (var id in selectedIds)
            {
                var prod = await _db.Products
                                    .Include(p => p.ProductImages)
                                    .FirstOrDefaultAsync(p => p.ProductId == id);
                if (prod == null) continue;

                foreach (var img in prod.ProductImages)
                {
                    var path = Path.Combine(_env.WebRootPath,
                                            "images", "products",
                                            Path.GetFileName(img.ImageUrl));
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                _db.ProductImages.RemoveRange(prod.ProductImages);
                _db.Products.Remove(prod);
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Product/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var prod = await _db.Products
                                .Include(p => p.Category)
                                .Include(p => p.ProductImages)
                                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (prod == null) return NotFound();

            var vm = new ProductDeleteViewModel
            {
                ProductId = prod.ProductId,
                ProductName = prod.ProductName,
                CategoryName = prod.Category?.CategoryName,
                Price = prod.Price,
                ImageUrls = prod.ProductImages
                                   .OrderByDescending(pi => pi.IsMain)
                                   .Select(pi => pi.ImageUrl)
                                   .ToList()
            };

            return View(vm);
        }

        // POST: /Admin/Product/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var prod = await _db.Products
                                .Include(p => p.ProductImages)
                                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (prod == null) return NotFound();

            foreach (var img in prod.ProductImages)
            {
                var path = Path.Combine(_env.WebRootPath,
                                        "images", "products",
                                        Path.GetFileName(img.ImageUrl));
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }

            _db.ProductImages.RemoveRange(prod.ProductImages);
            _db.Products.Remove(prod);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Product/Create
        public async Task<IActionResult> Create()
        {
            ViewData["Categories"] = new SelectList(
                await _db.Categories.ToListAsync(),
                "CategoryId", "CategoryName");
            return View(new ProductViewModel());
        }

        // POST: /Admin/Product/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel vm)
        {
            if (!ModelState.IsValid || vm.Images?.Count != 3)
            {
                ModelState.AddModelError("", "Phải upload đúng 3 ảnh và đầy đủ thông tin.");
                ViewData["Categories"] = new SelectList(
                    await _db.Categories.ToListAsync(),
                    "CategoryId", "CategoryName", vm.CategoryId);
                return View(vm);
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var product = new Product
            {
                ProductName = vm.ProductName,
                ProductDes = vm.ProductDes,
                AgeRange = vm.AgeRange,
                PieceCount = vm.PieceCount,
                Price = vm.Price,
                DiscountPrice = vm.DiscountPrice,
                PromotionStartDate = vm.PromotionStartDate,
                PromotionEndDate = vm.PromotionEndDate,
                CategoryId = vm.CategoryId,
                ProductStatus = vm.Status,
                StockQuantity = vm.StockQuantity,
                Rating = 0,
                IsFeatured = vm.IsFeatured,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId,
                Sold = 0
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            // Lưu 3 ảnh
            var folder = Path.Combine(_env.WebRootPath, "images", "products");
            for (int i = 0; i < vm.Images.Count; i++)
            {
                var file = vm.Images[i];
                var ext = Path.GetExtension(file.FileName);
                var fname = $"{Guid.NewGuid()}{ext}";
                var fpath = Path.Combine(folder, fname);
                using var fs = System.IO.File.Create(fpath);
                await file.CopyToAsync(fs);

                _db.ProductImages.Add(new ProductImage
                {
                    ProductId = product.ProductId,
                    ImageUrl = $"/images/products/{fname}",
                    IsMain = (i == 0)
                });
            }
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Product/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var prod = await _db.Products
                                .Include(p => p.ProductImages)
                                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (prod == null) return NotFound();

            var vm = new ProductViewModel
            {
                ProductId = prod.ProductId,
                ProductName = prod.ProductName,
                Price = prod.Price,
                ProductDes = prod.ProductDes,
                AgeRange = prod.AgeRange,
                PieceCount = prod.PieceCount,
                DiscountPrice = prod.DiscountPrice,
                PromotionStartDate = prod.PromotionStartDate,
                PromotionEndDate = prod.PromotionEndDate,
                CategoryId = prod.CategoryId ?? 0,
                Status = prod.ProductStatus,
                StockQuantity = prod.StockQuantity,
                IsFeatured = prod.IsFeatured ?? false
            };
            ViewData["Categories"] = new SelectList(
                await _db.Categories.ToListAsync(),
                "CategoryId", "CategoryName", prod.CategoryId);
            return View(vm);
        }

        // POST: /Admin/Product/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel vm)
        {
            if (id != vm.ProductId || !ModelState.IsValid || vm.Images?.Count != 3)
            {
                ModelState.AddModelError("", "Phải upload đúng 3 ảnh và đầy đủ thông tin.");
                ViewData["Categories"] = new SelectList(
                    await _db.Categories.ToListAsync(),
                    "CategoryId", "CategoryName", vm.CategoryId);
                return View(vm);
            }

            var product = await _db.Products
                                   .Include(p => p.ProductImages)
                                   .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null) return NotFound();

            // Cập nhật thông tin chung
            product.ProductName = vm.ProductName;
            product.Price = vm.Price;
            product.ProductDes = vm.ProductDes;
            product.AgeRange = vm.AgeRange;
            product.PieceCount = vm.PieceCount;
            product.DiscountPrice = vm.DiscountPrice;
            product.PromotionStartDate = vm.PromotionStartDate;
            product.PromotionEndDate = vm.PromotionEndDate;
            product.CategoryId = vm.CategoryId;
            product.ProductStatus = vm.Status;
            product.StockQuantity = vm.StockQuantity;
            product.IsFeatured = vm.IsFeatured;

            // Xóa ảnh cũ
            foreach (var img in product.ProductImages)
            {
                var path = Path.Combine(_env.WebRootPath,
                                        "images", "products",
                                        Path.GetFileName(img.ImageUrl));
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }
            _db.ProductImages.RemoveRange(product.ProductImages);

            // Lưu ảnh mới
            var folder = Path.Combine(_env.WebRootPath, "images", "products");
            for (int i = 0; i < vm.Images.Count; i++)
            {
                var file = vm.Images[i];
                var ext = Path.GetExtension(file.FileName);
                var fname = $"{Guid.NewGuid()}{ext}";
                var fpath = Path.Combine(folder, fname);
                using var fs = System.IO.File.Create(fpath);
                await file.CopyToAsync(fs);

                _db.ProductImages.Add(new ProductImage
                {
                    ProductId = product.ProductId,
                    ImageUrl = $"/images/products/{fname}",
                    IsMain = (i == 0)
                });
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}

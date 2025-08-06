using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebLego.Areas.Admin.Models;
using WebLego.DataSet.GdrService;

namespace WebLego.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [Route("Admin/[controller]/[action]/{id?}")]
    public class CategoryController : Controller
    {
        private readonly DbpouletLgv4Context _context;
        private const int DefaultPageSize = 10;

        public CategoryController(DbpouletLgv4Context context)
            => _context = context;

        // GET: /Admin/Category
        public async Task<IActionResult> Index(string? filterCode, string? filterName, int page = 1)
        {
            var query = _context.Categories.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filterCode))
                query = query.Where(c => EF.Functions.Like(c.CategoryId.ToString(), $"%{filterCode}%"));

            if (!string.IsNullOrWhiteSpace(filterName))
                query = query.Where(c => EF.Functions.Like(c.CategoryName, $"%{filterName}%"));

            int total = await query.CountAsync();
            var list = await query
                .OrderBy(c => c.CategoryId)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .ToListAsync();

            var vm = new CategoryIndexViewModel
            {
                FilterCode = filterCode,
                FilterName = filterName,
                Page = page,
                PageSize = DefaultPageSize,
                TotalItems = total,
                Categories = list
            };

            return View(vm);
        }

        // GET: /Admin/Category/Create
        [HttpGet]
        public IActionResult Create()
            => View(new CategoryViewModel());

        // POST: /Admin/Category/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            // Lấy user hiện tại (giả sử bạn lưu Id trong ClaimTypes.NameIdentifier)
            int currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var entity = new Category
            {
                CategoryName = vm.CategoryName,
                CreatedBy = currentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(entity);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Category/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var entity = await _context.Categories.FindAsync(id);
            if (entity == null) return NotFound();

            var vm = new CategoryViewModel
            {
                CategoryId = entity.CategoryId,
                CategoryName = entity.CategoryName
            };
            return View(vm);
        }

        // POST: Admin/Category/Edit
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategoryViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var entity = await _context.Categories.FindAsync(vm.CategoryId);
            if (entity == null) return NotFound();

            entity.CategoryName = vm.CategoryName;
            // (Không cập nhật CreatedBy/CreatedAt khi edit)

            _context.Categories.Update(entity);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Category/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var cat = await _context.Categories
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(c => c.CategoryId == id);
            if (cat == null) return NotFound();
            return View(cat);
        }

        // POST: /Admin/Category/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cat = await _context.Categories.FindAsync(id);
            if (cat == null) return NotFound();

            // Kiểm tra FK constraint
            bool inUse = await _context.Products.AnyAsync(p => p.CategoryId == id);
            if (inUse)
            {
                ModelState.AddModelError("", "Không thể xóa: danh mục này đang được sử dụng trong sản phẩm.");
                return View(cat);
            }

            _context.Categories.Remove(cat);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Category/DeleteSelected
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSelected(int[] selectedIds)
        {
            if (selectedIds == null || selectedIds.Length == 0)
                return RedirectToAction(nameof(Index));

            // nếu có sp dùng rồi
            var used = await _context.Products
                .Where(p => p.CategoryId.HasValue && selectedIds.Contains(p.CategoryId.Value))
                .Select(p => p.CategoryId.Value)
                .Distinct()
                .ToListAsync();

            if (used.Any())
            {
                TempData["BulkError"] =
                    $"Không thể xóa {used.Count} danh mục vì đang được sử dụng.";
                return RedirectToAction(nameof(Index));
            }

            // xóa batch
            var toDelete = _context.Categories
                                   .Where(c => selectedIds.Contains(c.CategoryId));
            _context.Categories.RemoveRange(toDelete);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}

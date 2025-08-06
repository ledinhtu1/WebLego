using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using WebLego.Areas.Admin.Models;

namespace WebLego.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    [Route("Admin/[controller]/[action]/{id?}")]
    public class OrderController : Controller
    {
        private readonly DbpouletLgv4Context _context;
        private const int DefaultPageSize = 10;

        public OrderController(DbpouletLgv4Context context)
            => _context = context;

        // GET: /Admin/Order
        public async Task<IActionResult> Index(
            string? filterOrderCode, string? filterCustomer, string? filterProductName,
            string? filterStatus, string? filterPaymentMethod, DateTime? filterOrderDate, int page = 1)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filterOrderCode))
                query = query.Where(o => EF.Functions.Like(o.OrderId.ToString(), $"%{filterOrderCode}%"));

            if (!string.IsNullOrWhiteSpace(filterCustomer))
                query = query.Where(o => o.User.FullName.Contains(filterCustomer));

            if (!string.IsNullOrWhiteSpace(filterProductName))
                query = query.Where(o => o.OrderDetails.Any(od => od.Product.ProductName.Contains(filterProductName)));

            if (!string.IsNullOrWhiteSpace(filterStatus))
                query = query.Where(o => o.OrderStatus == filterStatus);

            if (!string.IsNullOrWhiteSpace(filterPaymentMethod))
                query = query.Where(o => o.PaymentMethod == filterPaymentMethod);

            if (filterOrderDate.HasValue)
                query = query.Where(o => o.OrderDate.HasValue && o.OrderDate.Value.Date == filterOrderDate.Value.Date);

            int total = await query.CountAsync();
            var list = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .ToListAsync();

            var vm = new OrderIndexViewModel
            {
                FilterOrderCode = filterOrderCode,
                FilterCustomer = filterCustomer,
                FilterProductName = filterProductName,
                FilterStatus = filterStatus,
                FilterPaymentMethod = filterPaymentMethod,
                FilterOrderDate = filterOrderDate,
                Page = page,
                PageSize = DefaultPageSize,
                TotalItems = total,
                Orders = list
            };

            return View(vm);
        }

        // GET: /Admin/Order/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var entity = await _context.Orders.FindAsync(id);
            if (entity == null) return NotFound();

            var vm = new OrderEditViewModel
            {
                OrderId = entity.OrderId,
                OrderStatus = entity.OrderStatus,
                PaymentMethod = entity.PaymentMethod,
                ShippingFee = entity.ShippingFee,
                Discount = entity.Discount,
                TotalAmount = entity.TotalAmount,
                PaymentStatus = entity.PaymentStatus,
                AddressId = entity.AddressId
            };
            return View(vm);
        }

        // POST: /Admin/Order/Edit
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(OrderEditViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var entity = await _context.Orders.FindAsync(vm.OrderId);
            if (entity == null) return NotFound();

            entity.OrderStatus = vm.OrderStatus;
            entity.PaymentMethod = vm.PaymentMethod;
            entity.ShippingFee = vm.ShippingFee;
            entity.Discount = vm.Discount;
            entity.TotalAmount = vm.TotalAmount;
            entity.PaymentStatus = vm.PaymentStatus;
            entity.AddressId = vm.AddressId;

            _context.Orders.Update(entity);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Order/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null) return NotFound();
            return View(order);
        }

        // POST: /Admin/Order/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();

            _context.OrderDetails.RemoveRange(order.OrderDetails);
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Order/DeleteSelected
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSelected(int[] selectedIds)
        {
            if (selectedIds == null || selectedIds.Length == 0)
                return RedirectToAction(nameof(Index));

            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .Where(o => selectedIds.Contains(o.OrderId))
                .ToListAsync();

            _context.OrderDetails.RemoveRange(orders.SelectMany(o => o.OrderDetails));
            _context.Orders.RemoveRange(orders);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}

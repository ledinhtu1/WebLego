using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WebLego.Controllers
{
    public class OrderController : Controller
    {
        private readonly DbpouletLgv4Context _context;

        public OrderController(DbpouletLgv4Context context)
        {
            _context = context;
        }

        public IActionResult Checkout()
        {
            return View(); // View chứa html và js fetch API
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Auth");
            return View();
        }

        // ========== API: Đặt hàng ==========
        [HttpPost("/Order/api/checkout")]
        [Produces("application/json")]
        public async Task<IActionResult> CheckoutApi([FromBody] CheckoutApiModel model)
        {
            try
            {
                if (model == null)
                    return BadRequest(new { success = false, message = "Dữ liệu gửi lên không hợp lệ!" });

                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                    return Unauthorized(new { success = false, message = "Vui lòng đăng nhập lại." });

                if (model.SelectedProductIds == null || !model.SelectedProductIds.Any())
                    return BadRequest(new { success = false, message = "Chưa chọn sản phẩm!" });

                var address = await _context.UserAddresses
                    .FirstOrDefaultAsync(a => a.AddressId == model.SelectedAddressId && a.UserId == userId);
                if (address == null)
                    return BadRequest(new { success = false, message = "Địa chỉ không hợp lệ." });

                if (model.PaymentMethod != "COD" && model.PaymentMethod != "VNPAY")
                    return BadRequest(new { success = false, message = "Phương thức thanh toán không hợp lệ." });

                var customerProfile = await _context.CustomerProfiles
                    .FirstOrDefaultAsync(c => c.CustomerId == userId);
                var discountPercent = customerProfile?.DiscountCode switch
                {
                    "GIAM5" => 5,
                    "GIAM10" => 10,
                    _ => 0
                };

                var now = DateTime.Now;

                var cartItems = await _context.Carts
                    .Where(c => c.UserId == userId && model.SelectedProductIds.Contains(c.ProductId))
                    .Include(c => c.Product)
                    .ToListAsync();

                if (!cartItems.Any())
                    return BadRequest(new { success = false, message = "Không có sản phẩm trong giỏ!" });

                var subTotal = cartItems.Sum(i =>
                {
                    var price = (i.Product.DiscountPrice.HasValue && i.Product.PromotionStartDate <= now && i.Product.PromotionEndDate >= now)
                        ? i.Product.DiscountPrice.Value : i.Product.Price;
                    return i.Quantity * price;
                });

                var shippingFee = 30000;
                var discountAmount = subTotal * discountPercent / 100;
                var total = subTotal + shippingFee - discountAmount;

                var order = new Order
                {
                    UserId = userId.Value,
                    AddressId = model.SelectedAddressId,
                    OrderDate = now,
                    PaymentMethod = model.PaymentMethod,
                    ShippingFee = shippingFee,
                    TotalAmount = total,
                    OrderStatus = "Đang xử lý"
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var item in cartItems)
                {
                    var basePrice = (item.Product.DiscountPrice.HasValue && item.Product.PromotionStartDate <= now && item.Product.PromotionEndDate >= now)
                        ? item.Product.DiscountPrice.Value : item.Product.Price;
                    var finalPrice = basePrice - (basePrice * discountPercent / 100);

                    _context.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = order.OrderId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = finalPrice
                    });
                }

                _context.Carts.RemoveRange(cartItems);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, orderId = order.OrderId });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("/Order/api/list")]
        [Produces("application/json")]
        public async Task<IActionResult> ListOrders(string statusFilter = "all")
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Unauthorized(new { success = false, message = "Vui lòng đăng nhập lại!" });

            var query = _context.Orders
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                        .ThenInclude(p => p.ProductImages)
                .Where(o => o.UserId == userId.Value)
                .OrderByDescending(o => o.OrderDate)
                .AsQueryable();

            if (statusFilter != "all")
            {
                query = query.Where(o => o.OrderStatus == statusFilter);
            }

            var orders = await query.Select(o => new
            {
                orderId = o.OrderId,
                orderStatus = o.OrderStatus,
                totalAmount = o.TotalAmount,
                items = o.OrderDetails.Select(od => new
                {
                    productName = od.Product.ProductName,
                    quantity = od.Quantity,
                    price = od.UnitPrice,
                    imageUrl = od.Product.ProductImages
                                .Where(img => img.IsMain == true)
                                .Select(img => img.ImageUrl)
                                .FirstOrDefault() ?? "/images/placeholder.png"
                }).ToList()
            }).ToListAsync();

            return Json(new { success = true, orders });
        }



        [HttpGet("/Cart/api/checkoutinfo")]
        [Produces("application/json")]
        public IActionResult CheckoutInfo()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập lại!" });

            var addresses = _context.UserAddresses
                .Where(a => a.UserId == userId)
                .Select(a => new {
                    addressId = a.AddressId,
                    fullName = a.FullName,
                    phone = a.Phone,
                    province = a.Province,
                    district = a.District,
                    ward = a.Ward,
                    specificAddress = a.SpecificAddress,
                    isDefault = a.IsDefault ?? false
                }).ToList();

            var now = DateTime.Now;
            var cartItems = _context.Carts
                .Where(c => c.UserId == userId)
                .Include(c => c.Product)
                .ThenInclude(p => p.ProductImages)
                .ToList() // LẤY VỀ TRƯỚC!
                .Select(c => new {
                    productId = c.ProductId,
                    productName = c.Product.ProductName,
                    price = (
                        c.Product.DiscountPrice.HasValue &&
                        c.Product.PromotionStartDate <= now &&
                        c.Product.PromotionEndDate >= now
                    ) ? c.Product.DiscountPrice.Value : c.Product.Price,
                    quantity = c.Quantity,
                    imageUrl = c.Product.ProductImages.FirstOrDefault(i => i.IsMain == true)?.ImageUrl ?? "/images/placeholder.png",
                    total = (
                        (c.Product.DiscountPrice.HasValue &&
                         c.Product.PromotionStartDate <= now &&
                         c.Product.PromotionEndDate >= now
                        ) ? c.Product.DiscountPrice.Value : c.Product.Price) * c.Quantity
                }).ToList();

            var subTotal = cartItems.Sum(i => (decimal)i.total);
            var shippingFee = 30000;

            var profile = _context.CustomerProfiles.FirstOrDefault(p => p.CustomerId == userId);
            var discountCode = profile?.DiscountCode ?? "";
            var discountPercent = discountCode == "GIAM5" ? 5 : discountCode == "GIAM10" ? 10 : 0;
            var discountAmount = subTotal * discountPercent / 100;

            return Json(new
            {
                success = true,
                addresses,
                cartItems,
                subTotal,
                shippingFee,
                discountCode,
                discountAmount,
                total = subTotal + shippingFee - discountAmount
            });
        }

    }


}

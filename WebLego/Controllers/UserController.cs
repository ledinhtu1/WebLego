using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebLego.DataSet.GdrService;
using WebLego.Models.ViewModel;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading.Tasks;

namespace WebLego.Controllers
{
    public class UserController : Controller
    {
        private readonly DbpouletLgv4Context _context;

        public UserController(DbpouletLgv4Context context)
        {
            _context = context;
        }

        public IActionResult Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            Console.WriteLine("UserId in session: " + userId);
            if (userId == null)
                return RedirectToAction("Login", "Auth"); // Chuyển về trang đăng nhập nếu chưa login

            return View(); // Đã login thì hiển thị view
        }

        public IActionResult Favorites()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Auth");
            return View();
        }

        public IActionResult Addresses()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Auth");
            return View();
        }

        // =================== API: THÔNG TIN TÀI KHOẢN ===================
        [HttpGet("/User/api/profile")]
        [Produces("application/json")]
        public IActionResult GetProfileApi()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            Console.WriteLine(userId);
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var user = _context.Users
                .Where(u => u.UserId == userId)
                .Select(u => new
                {
                    fullName = u.FullName,
                    email = u.Email,
                    phone = u.Phone,
                    gender = u.Gender,
                    dateOfBirth = u.DateOfBirth,
                })
                .FirstOrDefault();

            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy tài khoản." });

            return Json(new { success = true, customer = user });
        }

        [HttpPost("/User/api/profile/update")]
        [Produces("application/json")]
        public async Task<IActionResult> UpdateProfileApi([FromBody] CustomerInfoViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy người dùng." });

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.Gender = model.Gender;
            user.DateOfBirth = model.DateOfBirth;

            try
            {
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Cập nhật thông tin thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        [HttpPost("/User/api/changepassword")]
        [Produces("application/json")]
        public async Task<IActionResult> ChangePasswordApi([FromBody] ChangePasswordApiModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập lại." });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Không tìm thấy người dùng." });

            if (!BCrypt.Net.BCrypt.Verify(model.OldPassword, user.UserPassword))
                return Json(new { success = false, message = "Mật khẩu cũ không chính xác." });

            if (BCrypt.Net.BCrypt.Verify(model.NewPassword, user.UserPassword))
                return Json(new { success = false, message = "Mật khẩu mới không được trùng với mật khẩu cũ." });

            if (model.NewPassword != model.ConfirmPassword)
                return Json(new { success = false, message = "Mật khẩu xác nhận không khớp." });

            if (!IsValidPassword(model.NewPassword))
            {
                return Json(new
                {
                    success = false,
                    message = "Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường, số và ký tự đặc biệt."
                });
            }

            user.UserPassword = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đổi mật khẩu thành công!" });
        }

        private bool IsValidPassword(string password)
        {
            return password.Length >= 8 &&
                   Regex.IsMatch(password, @"[A-Z]") &&
                   Regex.IsMatch(password, @"[a-z]") &&
                   Regex.IsMatch(password, @"\d") &&
                   Regex.IsMatch(password, @"[\W_]");
        }

        // =================== API: YÊU THÍCH ===================
        [HttpPost("/User/api/favorite/toggle")]
        [Produces("application/json")]
        public async Task<IActionResult> ToggleFavoriteApi([FromBody] FavoriteApiModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập để yêu thích sản phẩm." });

            var favorite = await _context.Favorites
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == model.ProductId);

            if (favorite == null)
            {
                _context.Favorites.Add(new Favorite { UserId = userId.Value, ProductId = model.ProductId });
                await _context.SaveChangesAsync();
                return Json(new { success = true, isFavorite = true });
            }
            else
            {
                _context.Favorites.Remove(favorite);
                await _context.SaveChangesAsync();
                return Json(new { success = true, isFavorite = false });
            }
        }

        [HttpGet("/User/api/favorite/check")]
        [Produces("application/json")]
        public IActionResult CheckFavoriteApi(int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, isFavorite = false });

            var isFavorite = _context.Favorites.Any(f => f.UserId == userId && f.ProductId == productId);
            return Json(new { success = true, isFavorite });
        }

        [HttpGet("/User/api/favorites")]
        [Produces("application/json")]
        public async Task<IActionResult> GetFavoritesApi()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var favorites = await _context.Favorites
                .Where(f => f.UserId == userId)
                .Include(f => f.Product)
                .ThenInclude(p => p.ProductImages)
                .Select(f => new
                {
                    productId = f.ProductId,
                    productName = f.Product.ProductName,
                    price = f.Product.Price,
                    discountPrice = f.Product.DiscountPrice,
                    images = f.Product.ProductImages.Select(pi => new { pi.ImageUrl, pi.IsMain }).ToList()
                })
                .ToListAsync();

            return Json(new { success = true, favorites });
        }

        // =================== API: ĐỊA CHỈ ===================
        [HttpGet("/User/api/addresses")]
        [Produces("application/json")]
        public IActionResult GetAddressesApi()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var addresses = _context.UserAddresses
                .Where(a => a.UserId == userId)
                .Select(a => new
                {
                    addressId = a.AddressId,
                    fullName = a.FullName,
                    phone = a.Phone,
                    province = a.Province,
                    district = a.District,
                    ward = a.Ward,
                    specificAddress = a.SpecificAddress,
                    addressType = a.AddressType,
                    isDefault = a.IsDefault ?? false
                }).ToList();

            return Json(new { success = true, addresses });
        }

        [HttpPost("/User/api/addresses/setdefault")]
        [Produces("application/json")]
        public IActionResult SetDefaultAddressApi([FromBody] SetDefaultAddressApiModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var addresses = _context.UserAddresses.Where(a => a.UserId == userId);
            foreach (var addr in addresses)
                addr.IsDefault = addr.AddressId == model.AddressId;

            _context.SaveChanges();
            return Json(new { success = true });
        }

        [HttpPost("/User/api/addresses/add")]
        [Produces("application/json")]
        public IActionResult AddAddressApi([FromBody] AddressViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var address = new UserAddress
            {
                UserId = userId.Value,
                FullName = model.FullName,
                Phone = model.Phone,
                Province = model.Province,
                District = model.District,
                Ward = model.Ward,
                SpecificAddress = model.SpecificAddress,
                AddressType = model.AddressType,
                IsDefault = false
            };

            _context.UserAddresses.Add(address);
            _context.SaveChanges();
            return Json(new { success = true, message = "Thêm địa chỉ thành công!" });
        }

        [HttpPost("/User/api/addresses/delete")]
        [Produces("application/json")]
        public IActionResult DeleteAddressApi([FromBody] DeleteAddressApiModel model)
        {
            var address = _context.UserAddresses.Find(model.AddressId);
            if (address == null)
                return Json(new { success = false, message = "Địa chỉ không tồn tại!" });

            _context.UserAddresses.Remove(address);
            _context.SaveChanges();
            return Json(new { success = true, message = "Xóa địa chỉ thành công!" });
        }

        [HttpPost("/User/api/addresses/update")]
        [Produces("application/json")]
        public IActionResult UpdateAddressApi([FromBody] AddressViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Bạn chưa đăng nhập." });

            var address = _context.UserAddresses.FirstOrDefault(a => a.AddressId == model.AddressId && a.UserId == userId);
            if (address == null)
                return Json(new { success = false, message = "Địa chỉ không tồn tại!" });

            address.FullName = model.FullName;
            address.Phone = model.Phone;
            address.Province = model.Province;
            address.District = model.District;
            address.Ward = model.Ward;
            address.SpecificAddress = model.SpecificAddress;
            address.AddressType = model.AddressType;

            _context.SaveChanges();

            return Json(new { success = true, message = "Cập nhật địa chỉ thành công!" });
        }

        // =================== API MODELS ===================
        public class ChangePasswordApiModel
        {
            public string OldPassword { get; set; }
            public string NewPassword { get; set; }
            public string ConfirmPassword { get; set; }
        }
        public class FavoriteApiModel
        {
            public int ProductId { get; set; }
        }
        public class SetDefaultAddressApiModel
        {
            public int AddressId { get; set; }
        }
        public class DeleteAddressApiModel
        {
            public int AddressId { get; set; }
        }
    }
}

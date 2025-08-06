using Microsoft.AspNetCore.Mvc;
using WebLego.DataSet.GdrService;
using WebLego.Models.ViewModel;
using Microsoft.EntityFrameworkCore;
using WebLego.Services;
using Microsoft.AspNetCore.Http;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace WebLego.Controllers
{
    public class AuthController : Controller
    {
        private readonly DbpouletLgv4Context _context;
        private readonly EmailService _emailService;

        public AuthController(DbpouletLgv4Context context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ==== MVC: REGISTER ====
        [HttpGet("/Auth/Register")]
        public IActionResult Register() => View();

        [HttpPost("/Auth/Register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) 
                return View(model);

            // Kiểm trùng Email/Phone
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email đã tồn tại.");
                return View(model);
            }
            if (await _context.Users.AnyAsync(u => u.Phone == model.Phone))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                Phone = model.Phone,
                UserPassword = BCrypt.Net.BCrypt.HashPassword(model.UserPassword),
                RoleId = 1,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Tạo CustomerProfile nếu RoleId=1
            _context.CustomerProfiles.Add(new CustomerProfile { CustomerId = user.UserId });
            await _context.SaveChangesAsync();

            // Gửi email chào mừng
            var body = $"<p>Chào <strong>{user.FullName}</strong>, cảm ơn bạn đã đăng ký tại PouletLG!</p>";
            await _emailService.SendEmailAsync(user.Email, "Chào mừng đến PouletLG", body);

            return RedirectToAction("Login");
        }

        // ==== MVC: LOGIN ====
        [HttpGet("/Auth/Login")]
        public IActionResult Login() => View();

        [HttpPost("/Auth/Login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email == model.EmailOrPhone || u.Phone == model.EmailOrPhone);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.UserPassword, user.UserPassword))
            {
                ModelState.AddModelError("", "Thông tin đăng nhập không đúng.");
                return View(model);
            }

            // Session + Claims
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserFullName", user.FullName);

            var claims = new List<Claim> {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.RoleId.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });

            return RedirectToAction("Index", "Home");
        }

        // ==== MVC: LOGOUT ====
        [HttpGet("/Auth/Logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // ==== MVC: FORGOT PASSWORD ====
        [HttpGet("/Auth/ForgotPassword")]
        public IActionResult ForgotPassword() => View();

        [HttpPost("/Auth/ForgotPassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string emailOrPhone)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email == emailOrPhone || u.Phone == emailOrPhone);
            if (user == null)
            {
                ModelState.AddModelError("", "Không tìm thấy tài khoản.");
                return View();
            }

            var otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("ResetOTP", otp);
            HttpContext.Session.SetString("ResetUser", user.Email);

            await _emailService.SendEmailAsync(user.Email, "OTP khôi phục mật khẩu", $"Mã OTP của bạn: <strong>{otp}</strong>");
            return RedirectToAction("VerifyOtp");
        }

        // ==== MVC: VERIFY OTP ====
        [HttpGet("/Auth/VerifyOtp")]
        public IActionResult VerifyOtp() => View();

        [HttpPost("/Auth/VerifyOtp")]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(string otp)
        {
            if (HttpContext.Session.GetString("ResetOTP") != otp)
            {
                ModelState.AddModelError("", "OTP không đúng.");
                return View();
            }
            return RedirectToAction("ResetPassword");
        }

        // ==== MVC: RESET PASSWORD ====
        [HttpGet("/Auth/ResetPassword")]
        public IActionResult ResetPassword() => View();

        [HttpPost("/Auth/ResetPassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
                return View();
            }
            if (!IsValidPassword(newPassword))
            {
                ModelState.AddModelError("", "Mật khẩu phải có ít nhất 8 ký tự, chữ hoa, thường, số và ký tự đặc biệt.");
                return View();
            }

            var email = HttpContext.Session.GetString("ResetUser");
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null) return RedirectToAction("Login");

            user.UserPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove("ResetOTP");
            HttpContext.Session.Remove("ResetUser");

            return RedirectToAction("Login");
        }

        // ==== API ACTIONS ====

        [HttpPost("/Auth/api/register")]
        [Produces("application/json")]
        public async Task<IActionResult> RegisterApi([FromBody] RegisterViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                    return Conflict(new { success = false, message = "Email đã tồn tại." });

                if (await _context.Users.AnyAsync(u => u.Phone == model.Phone))
                    return Conflict(new { success = false, message = "Số điện thoại đã tồn tại." });

                if (!IsValidPassword(model.UserPassword))
                    return BadRequest(new { success = false, message = "Mật khẩu không đủ mạnh." });

                var user = new User
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    Phone = model.Phone,
                    UserPassword = BCrypt.Net.BCrypt.HashPassword(model.UserPassword),
                    RoleId = 1,
                    Gender = model.Gender,
                    DateOfBirth = model.DateOfBirth,
                    UserStatus = "Hoạt động", // hoặc giá trị mặc định phù hợp
                    CreatedAt = DateTime.Now
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                _context.CustomerProfiles.Add(new CustomerProfile { CustomerId = user.UserId });
                await _context.SaveChangesAsync();

                var body = $"<p>Chào <strong>{user.FullName}</strong>, cảm ơn bạn đăng ký!</p>";
                await _emailService.SendEmailAsync(user.Email, "Chào mừng đến PouletLG", body);

                return Ok(new { success = true, redirect = "/Auth/Login" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.InnerException?.Message ?? ex.Message });
            }

        }


        [HttpPost("/Auth/api/login")]
        [Produces("application/json")]
        public async Task<IActionResult> LoginApi([FromBody] LoginViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var user = await _context.Users.FirstOrDefaultAsync(u =>
                    u.Email == model.EmailOrPhone || u.Phone == model.EmailOrPhone);

                if (user == null || string.IsNullOrEmpty(user.UserPassword) ||
                    !BCrypt.Net.BCrypt.Verify(model.UserPassword, user.UserPassword))
                {
                    return Unauthorized(new { success = false, message = "Đăng nhập thất bại." });
                }

                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("UserFullName", user.FullName);

                var claims = new List<Claim> {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.RoleId.ToString())
        };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity),
                    new AuthenticationProperties { IsPersistent = true });

                return Ok(new { success = true, redirect = "/" });
            }
            catch (Exception ex)
            {
                // Luôn trả JSON!
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }


        [HttpPost("/Auth/api/forgot-password")]
        [Produces("application/json")]
        public async Task<IActionResult> ForgotPasswordApi([FromBody] ForgotPasswordViewModel vm)
        {
            if (string.IsNullOrEmpty(vm.EmailOrPhone))
                return BadRequest(new { success = false, message = "Thiếu thông tin." });

            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email == vm.EmailOrPhone || u.Phone == vm.EmailOrPhone);
            if (user == null)
                return NotFound(new { success = false, message = "Tài khoản không tồn tại." });

            var otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("ResetOTP", otp);
            HttpContext.Session.SetString("ResetUser", user.Email);
            await _emailService.SendEmailAsync(user.Email, "OTP khôi phục mật khẩu", $"OTP: <strong>{otp}</strong>");

            return Ok(new { success = true });
        }

        [HttpPost("/Auth/api/verify-otp")]
        [Produces("application/json")]
        public IActionResult VerifyOtpApi([FromBody] VerifyOtpViewModel vm)
        {
            if (HttpContext.Session.GetString("ResetOTP") != vm.Otp)
                return BadRequest(new { success = false, message = "OTP không đúng." });
            return Ok(new { success = true });
        }

        [HttpPost("/Auth/api/reset-password")]
        [Produces("application/json")]
        public async Task<IActionResult> ResetPasswordApi([FromBody] ResetPasswordViewModel vm)
        {
            if (vm.NewPassword != vm.ConfirmPassword)
                return BadRequest(new { success = false, message = "Xác nhận không khớp." });
            if (!IsValidPassword(vm.NewPassword))
                return BadRequest(new { success = false, message = "Mật khẩu không đủ mạnh." });

            var email = HttpContext.Session.GetString("ResetUser");
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return NotFound(new { success = false });

            user.UserPassword = BCrypt.Net.BCrypt.HashPassword(vm.NewPassword);
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove("ResetOTP");
            HttpContext.Session.Remove("ResetUser");

            return Ok(new { success = true, redirect = "/Auth/Login" });
        }

        private bool IsValidPassword(string pwd) =>
            pwd.Length >= 8 &&
            Regex.IsMatch(pwd, @"[A-Z]") &&
            Regex.IsMatch(pwd, @"[a-z]") &&
            Regex.IsMatch(pwd, @"\d") &&
            Regex.IsMatch(pwd, @"\W");
    }
}

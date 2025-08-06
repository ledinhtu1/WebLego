using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebLego.DataSet.GdrService;
using WebLego.Areas.Admin.Models;

namespace WebLego.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("Admin/[controller]/[action]")]
    public class AccountController : Controller
    {
        private readonly DbpouletLgv4Context _db;
        public AccountController(DbpouletLgv4Context db) => _db = db;

        // GET: /Admin/Account
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int? SelectedRoleId, string? SelectedStatus)
        {
            var q = _db.Users
            .Include(u => u.Role)
            .Include(u => u.CustomerProfile)
            .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(u => u.FullName.Contains(search!) || u.Email.Contains(search!));
            if (SelectedRoleId.HasValue)
                q = q.Where(u => u.RoleId == SelectedRoleId.Value);
            if (!string.IsNullOrWhiteSpace(SelectedStatus))
                q = q.Where(u => u.UserStatus == SelectedStatus);

            var list = await q
            .OrderBy(u => u.UserId)
            .Select(u => new AccountIndexVm
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                RoleName = u.Role.RoleName,
                Level = u.CustomerProfile != null
            ? u.CustomerProfile.CustomerRank
            : null,
                Status = u.UserStatus
            })
            .ToListAsync();

            var vm = new AccountIndexPageVm
            {
                Accounts = list,
                Search = search,
                SelectedRoleId = SelectedRoleId,
                SelectedStatus = SelectedStatus,
                Roles = await _db.Roles
            .Select(r => new SelectListItem(r.RoleName, r.RoleId.ToString()))
            .ToListAsync(),
                Statuses = new List<SelectListItem>
        {
        new("Không hoạt động","Không hoạt động"),
        new("Hoạt động","Hoạt động")
        }
            };
            return View(vm);
        }

        // GET: /Admin/Account/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new AccountEditVm
            {
                Status = "Hoạt động",
                CreatedAt = DateTime.Now
            };
            await PopulateDropdowns(vm);
            return View("Edit", vm);
        }

        // POST: /Admin/Account/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccountEditVm vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(vm);
                return View("Edit", vm);
            }

            var u = new User
            {
                FullName = vm.FullName!,
                Email = vm.Email!,
                DateOfBirth = vm.DateOfBirth,
                RoleId = vm.RoleId!.Value,
                UserStatus = vm.Status!,
                CreatedAt = DateTime.Now,
                UserPassword = string.IsNullOrWhiteSpace(vm.Password)
                                   ? null
                                   : HashPassword(vm.Password!)
            };

            if (vm.RoleId == 1) // nếu tạo khách hàng
            {
                u.CustomerProfile = new CustomerProfile
                {
                    CustomerRank = vm.Level!
                    // RewardPoints = vm.RewardPoints
                };
            }

            _db.Users.Add(u);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Account/Edit/16
        [HttpGet("{id}")]
        public async Task<IActionResult> Edit(int id)
        {
            var u = await _db.Users
                             .Include(x => x.CustomerProfile)
                             .FirstOrDefaultAsync(x => x.UserId == id);
            if (u == null) return NotFound();

            var vm = new AccountEditVm
            {
                UserId = u.UserId,
    FullName = u.FullName,
    Email = u.Email,
    DateOfBirth = u.DateOfBirth,
    RoleId = u.RoleId,
    Level = u.CustomerProfile?.CustomerRank ?? "",
    RewardPoints = 0,
    Status = u.UserStatus,
    CreatedAt = u.CreatedAt
            };
            await PopulateDropdowns(vm);
            return View(vm);
        }

        // POST: /Admin/Account/Edit/16
        [HttpPost("{id}"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AccountEditVm vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(vm);
                return View(vm);
            }

            var u = await _db.Users
                             .Include(x => x.CustomerProfile)
                             .FirstOrDefaultAsync(x => x.UserId == id);
            if (u == null) return NotFound();

            // cập nhật chung
            u.FullName = vm.FullName!;
            u.Email = vm.Email!;
            u.DateOfBirth = vm.DateOfBirth;
            u.RoleId = vm.RoleId!.Value;
            u.UserStatus = vm.Status!;
            if (!string.IsNullOrWhiteSpace(vm.Password))
                u.UserPassword = HashPassword(vm.Password!);

            // quản lý CustomerProfile
            if (vm.RoleId == 1)
            {
                if (u.CustomerProfile == null)
                    u.CustomerProfile = new CustomerProfile { CustomerId = u.UserId };
                u.CustomerProfile.CustomerRank = vm.Level!;
                // u.CustomerProfile.RewardPoints = vm.RewardPoints;
            }
            else if (u.CustomerProfile != null)
            {
                _db.CustomerProfiles.Remove(u.CustomerProfile);
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Account/Delete/16
        [HttpPost("{id}"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var u = await _db.Users
                             .Include(x => x.CustomerProfile)
                             .FirstOrDefaultAsync(x => x.UserId == id);
            if (u != null)
            {
                if (u.CustomerProfile != null)
                    _db.CustomerProfiles.Remove(u.CustomerProfile);
                _db.Users.Remove(u);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns(AccountEditVm vm)
        {
            vm.Roles = await _db.Roles
                                .Select(r => new SelectListItem(r.RoleName, r.RoleId.ToString()))
                                .ToListAsync();
            vm.Levels = new List<SelectListItem> {
                new("Đồng","Đồng"),
                new("Bạc","Bạc"),
                new("Vàng","Vàng")
            };
            vm.Statuses = new List<SelectListItem> {
                new("Không hoạt động","Không hoạt động"),
                new("Hoạt động","Hoạt động")
            };
        }

        private string HashPassword(string pw)
        {
            // TODO: thay thành hàm hash thật
            return pw;
        }
    }
}

// Areas/Admin/Models/AccountEditVm.cs
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebLego.Areas.Admin.Models
{
    public class AccountEditVm
    {
        public int UserId { get; set; }

        [Required, Display(Name = "Họ và tên")]
        public string? FullName { get; set; }

        [Required, EmailAddress]
        public string? Email { get; set; }

        [DataType(DataType.Date), Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [Required, Display(Name = "Vai trò")]
        public int? RoleId { get; set; }

        [DataType(DataType.Password), Display(Name = "Mật khẩu")]
        public string? Password { get; set; }

        [Display(Name = "Điểm thưởng")]
        public int RewardPoints { get; set; }

        [Display(Name = "Cấp độ khách hàng")]
        public string? Level { get; set; }

        [Required, Display(Name = "Trạng thái")]
        public string? Status { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime? CreatedAt { get; set; }

        public List<SelectListItem> Roles { get; set; } = new();
        public List<SelectListItem> Levels { get; set; } = new();
        public List<SelectListItem> Statuses { get; set; } = new();
    }
}

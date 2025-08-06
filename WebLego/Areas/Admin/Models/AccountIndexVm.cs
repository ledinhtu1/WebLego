// Areas/Admin/Models/AccountIndexVm.cs
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace WebLego.Areas.Admin.Models
{
    public class AccountIndexVm
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string RoleName { get; set; } = "";
        public string? Level { get; set; }
        public string Status { get; set; } = "";
    }

    public class AccountIndexPageVm
    {
        public List<AccountIndexVm> Accounts { get; set; } = new();
        public string? Search { get; set; }
        public int? SelectedRoleId { get; set; }
        public string? SelectedStatus { get; set; }
        public List<SelectListItem> Roles { get; set; } = new();
        public List<SelectListItem> Statuses { get; set; } = new();
    }
}

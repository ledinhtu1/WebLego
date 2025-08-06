using System.ComponentModel.DataAnnotations;

namespace WebLego.Models.ViewModel
{
    public class ForgotPasswordViewModel
    {
        [Required] public string EmailOrPhone { get; set; }
    }
}

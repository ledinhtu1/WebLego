using System.ComponentModel.DataAnnotations;

namespace WebLego.Models.ViewModel
{
    public class ResetPasswordViewModel
    {
        [Required, MinLength(8)]
        public string NewPassword { get; set; }

        [Required, Compare("NewPassword")]
        public string ConfirmPassword { get; set; }
    }
}
